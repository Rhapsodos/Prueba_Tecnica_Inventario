# Base de Datos de Inventario

Base de datos SQL Server dockerizada para gestionar productos, categorías y movimientos de inventario, lista para que una API REST en .NET la consuma.

## Critical rules

1. Read `docs/brief.md` before anything else: it is what the owner agreed to.
2. Work on `develop`; `main` is stable. Never force-push.
3. Several agents build features at the same time: stay inside your feature, never bind a fixed
   port in tests, and keep shared files (routes, menus, design tokens) small and additive.
4. Every feature brings its own tests, and the `validate` command must pass before it is done.
5. Decisions for the owner (in the brief) follow the assumed answer, kept in one obvious place.
6. Conventional Commits. No secrets in git.

## Stack at a glance

SQL Server 2022 in Docker (`docker-compose.yml`) plus .NET 10 tooling only — **no Node, no npm**.
The "app" is the database: T-SQL scripts build it, xUnit + Testcontainers prove it.
There is no UI; `docs/index.html` is just the landing page with the name and one-liner.
Feature `api-rest` adds a .NET 10 REST API in `src/` (CQRS: EF Core reads, Dapper writes) that
connects as `InventarioApi` via the env var `INVENTARIO_DB_CONNECTION`. API code follows the
owner's Clean Code rules (brief): English only, no blank line inside code except before `return`,
one type per file, block-scoped namespaces; `tests/Inventario.UnitTests/CleanCode` checks them.
Feature `api-seguridad-docker` protects it as an OAuth2 resource server (JWT from Keycloak, scopes
`inventario.read` / `inventario.write`); integration tests sign their own tokens, no Keycloak needed.

## Commands

| What | Command |
| --- | --- |
| Install (restore, lockfile enforced) | `dotnet restore InventarioDb.sln --locked-mode` |
| Run locally | `cp .env.example .env` then `docker compose up` (host port = `PORT` in `.env`; `PORT=0` picks a free one, see `docker compose port db 1433`) |
| Test | `dotnet test InventarioDb.sln` (needs Docker running) |
| Run everything (db + init + Keycloak + API) | `cp .env.example .env` then `docker compose up --build -d` (API at `localhost:API_PORT`, default 5080) |
| Run the API outside Docker | `docker compose up -d db init keycloak`, set `INVENTARIO_DB_CONNECTION` and `INVENTARIO_AUTH_*` (README), then `dotnet run --project src/Inventario.Api` |
| Coverage | `dotnet tool restore`, then the commands in README, section "Cobertura" (`coverage.runsettings`) |
| T-SQL tests against the running stack | `scripts/run-tests.sh` or `scripts/run-tests.ps1` |
| **Validate** (must pass before a feature is done) | `dotnet format InventarioDb.sln --verify-no-changes && dotnet build InventarioDb.sln --no-restore && dotnet test InventarioDb.sln --no-build` |

The validate command is also in `.project/project.yml`. Lint = `dotnet format` + analyzers with
warnings as errors (`Directory.Build.props`); typecheck = `dotnet build`.

## Layout

```
InventarioDb.sln
global.json                  SDK: 10.0.100, rolls forward to newer majors
Directory.Build.props        net10.0, nullable, analyzers, warnings as errors, lockfiles on
Directory.Packages.props     every NuGet version pinned here (Central Package Management)
docker-compose.yml           db + init (catalogo-docker) + keycloak + api (api-seguridad-docker)
Dockerfile                   API image (SDK build with --locked-mode, runtime as non-root `app`)
keycloak/realm-inventario.json  OAuth2 realm: clients, scopes, audience; secrets via ${ENV} placeholders
.env.example                 ports, passwords and OAuth2 client secrets; copy to .env (git-ignored)
dotnet-tools.json            local tools (ReportGenerator for coverage)
database/
  scripts/NNN_*.sql          numbered, idempotent T-SQL; run in name order
  tests/NNN_*.sql            T-SQL tests; fail by THROW
  README.md                  numbering ranges per feature and script rules
design/tokens.json           design tokens (single source); tokens.css mirrors it for HTML
docs/brief.md                what the owner agreed to
docs/index.html              first screen: name + one-liner, styled only with tokens
scripts/run-tests.{sh,ps1}   run database/tests against the compose stack
tests/InventarioDb.Tests/    xUnit project
  Infrastructure/            RepoPaths, SqlBatchSplitter (GO), SqlScriptRunner, SqlServerFixture
  Smoke/                     smoke tests of the base
src/Inventario.Domain/       API: entities with invariants (Category, Product, InventoryMovement)
src/Inventario.Application/  API: CQRS commands/queries, validators, business rules, ports
src/Inventario.Infrastructure/ API: EF Core read side, Dapper write side, SQL error translation
src/Inventario.Api/          API: controllers, ProblemDetails (Spanish), composition root
tests/Inventario.UnitTests/  API unit tests + Clean Code rule checks (no Docker)
tests/Inventario.IntegrationTests/ API end to end over its own SQL Server container
```

## How tests work

- `SqlServerFixture` starts one SQL Server 2022 container per run with Testcontainers on a
  **random port**, then runs all of `database/scripts` **twice** (idempotency check).
- Every `database/tests/*.sql` becomes its own test case (`SqlTestFiles`) — adding a file is enough.
- C# tests that need the database: `[Collection(SqlServerGroup.Name)]` and take `SqlServerFixture`
  in the constructor; `ConnectionString` points at `master` as `sa`.
- Each script/test file runs on a fresh connection starting in `master`: begin with `USE InventarioDB;`.
- Never bind a fixed port, anywhere. Docker must be running for `dotnet test`.

## Conventions for builders

- **Each feature brings its own tests**: T-SQL in `database/tests/` and/or C# in
  `tests/InventarioDb.Tests/<FeatureName>/`. Validate must pass before the feature is done.
- Number ranges so parallel features never collide: `000–099` base, `100–199` `catalogo-docker`,
  `200–299` `movimientos-stock` (details in `database/README.md`). Names: `NNN_PascalCase.sql`.
- Scripts are idempotent (`IF NOT EXISTS`, `CREATE OR ALTER`, `MERGE`); batches split by `GO`.
- Tables and columns in Spanish, PascalCase (`Productos`, `StockActual`, `FechaCreacion`).
- New NuGet packages: add the version to `Directory.Packages.props`, restore, commit the updated
  `packages.lock.json`.
- Shared files (`docker-compose.yml`, `.env.example`, `README.md`, `design/tokens.*`,
  `Directory.*.props`): small, additive edits only. `catalogo-docker` owns adding the `init`
  service, volume, healthcheck and app-user credentials to compose.
- Owner decisions (brief, "Decisions for the owner"): follow the assumed answer and keep each in
  one obvious place (e.g. a comment at the top of the script that implements it).
- Secrets only in `.env` (git-ignored). Conventional Commits. Work on `develop`.

## Design tokens

`design/tokens.json` is the single source (palette `#1f2937` primary, `#3b82f6` accent, system
fonts, spacing `space.1–5`, radius `sm/md`). `design/tokens.css` mirrors it as CSS variables for
any HTML; a test checks they agree. Never hard-code colours elsewhere.
