# Seguridad, documentación y despliegue de la API (`api-seguridad-docker`)

Built on `develop` (database + API merged).

## Goal

`docker compose up --build` starts SQL Server, the one-shot `init`, a Keycloak OAuth2
authorization server and the API. Every API endpoint (except `/health`) requires an OAuth2 bearer
token; Swagger documents every endpoint, its responses and the OAuth2 flow, and can request a token
itself. Critical components have unit tests with measured coverage, and the README explains how to
configure, run and test everything.

## Decisions (and why)

1. **OAuth2 with Keycloak as the authorization server; the API is a resource server.** The API
   only validates JWT access tokens (`Microsoft.AspNetCore.Authentication.JwtBearer`): issuer,
   audience `inventario-api`, signature (keys from the issuer's discovery document) and lifetime.
   It never issues tokens. *Why:* a real, standard authorization server instead of home-made token
   code; any OAuth2/OIDC server can replace Keycloak by changing environment variables.
2. **Client credentials grant** (machine to machine, the typical client of an inventory API).
   The realm `inventario` (imported from `keycloak/realm-inventario.json`) has two clients:
   `inventario-client` (scopes `inventario.read` + `inventario.write`) and `inventario-reader`
   (`inventario.read` only, to show a 403). Secrets come from `.env` through placeholders in the
   realm file.
3. **Authorization by scope**: `GET` needs `inventario.read`; `POST`, `PUT`, `DELETE` need
   `inventario.read` and `inventario.write`. A fallback policy requires an authenticated caller on
   every endpoint, so a new endpoint is protected by default. `/health` is the only anonymous one.
4. **401 and 403 are `application/problem+json` in Spanish**, like the other errors.
5. **Issuer inside Docker**: Keycloak publishes `KC_HOSTNAME=http://localhost:${KEYCLOAK_PORT}`
   so every token has the same issuer whether it was requested from the host or from a container;
   the API reads the discovery document through the internal name (`INVENTARIO_AUTH_METADATA_ADDRESS`,
   `KC_HOSTNAME_BACKCHANNEL_DYNAMIC=true`). Because the issuer contains the host port, `KEYCLOAK_PORT`
   is a fixed value from `.env` (default 8081), not `0`.
6. **Configuration from environment variables** (owner rule): `INVENTARIO_AUTH_AUTHORITY`,
   `INVENTARIO_AUTH_AUDIENCE` (required), `INVENTARIO_AUTH_METADATA_ADDRESS`,
   `INVENTARIO_AUTH_TOKEN_URL`, `INVENTARIO_AUTH_REQUIRE_HTTPS` (optional). The API refuses to start
   without the required ones. `RequireHttps=false` only because the local Keycloak runs on http.
7. **Swagger**: XML comments of the controllers and contracts, every response code, the OAuth2
   client-credentials security scheme and a security requirement on every protected operation.
8. **Docker**: multi-stage `Dockerfile` (SDK image builds with `--locked-mode`, the runtime image runs
   as the non-root `app` user). Compose adds `keycloak` (healthcheck) and `api`
   (`depends_on`: `init` completed successfully and `keycloak` healthy). The API connects as
   `InventarioApi`, never as `sa`.
9. **Tests**: integration tests sign their own tokens with a test key and point the JWT options at
   it (no Keycloak in `dotnet test`, no fixed port). Unit tests cover the critical pieces: domain,
   handlers, validators, error mapping (database → application → HTTP), scope checks. Coverage with
   `coverlet.collector` + ReportGenerator (local tool) from `coverage.runsettings`.
10. **SQL error translation becomes testable**: `SqlCommandRunner` turns a `SqlException` into a
    `DatabaseError(Number, Message)` and `DatabaseErrorTranslator` maps it; no SQL Server needed.

## Out of scope

User accounts and login screens, HTTPS certificates for production, a production Keycloak setup
(the compose one runs `start-dev`), refresh tokens.
