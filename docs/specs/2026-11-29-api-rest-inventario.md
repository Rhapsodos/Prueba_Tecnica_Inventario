# API REST de inventario (`api-rest`)

Built on `develop` (catalog + movements merged). The API consumes `InventarioDB` as the
limited user `InventarioApi`; no database change is needed.

## Goal

A .NET 10 REST API with CRUD for categories and products and an endpoint to register inventory
movements, using Entity Framework Core for reads and Dapper for writes behind a CQRS split,
built test-first, following SOLID and the owner's Clean Code rules (brief, feature `api-rest`).

## Layout (Clean Architecture)

```
src/Inventario.Domain          entities with behaviour (Category, Product), MovementType, DomainRuleException
src/Inventario.Application     CQRS contracts, commands + handlers + validators, query + response contracts,
                               write-repository interfaces, application exceptions, validation decorator
src/Inventario.Infrastructure  EF Core read side (DbContext, mappings, query handlers),
                               Dapper write side (repositories, stored procedure), SQL error translation
src/Inventario.Api             controllers, request contracts, ProblemDetails error handling, composition root
tests/Inventario.UnitTests          domain, validators, handlers, decorator, Clean Code rule checks (no Docker)
tests/Inventario.IntegrationTests   the real API over a Testcontainers SQL Server built from database/scripts
```

Dependencies point inwards: Api → Infrastructure → Application → Domain.

## Decisions (and why)

1. **CQRS without a mediator library.** `ICommandHandler<TCommand, TResult>` and
   `IQueryHandler<TQuery, TResult>`; controllers receive the handler they need with
   `[FromServices]`. *Why:* explicit dependencies (ISP), no reflection, and MediatR is no longer
   free for commercial use.
2. **Reads = EF Core, no tracking**, projecting straight to response records. Query handlers live
   in Infrastructure (they *are* the read model); Application only defines the query and response
   contracts. **Writes = Dapper** in write repositories behind Application interfaces; command
   handlers hold the business rules and use domain entities.
3. **Validation**: FluentValidation validators per command, run by a
   `ValidationCommandHandlerDecorator` (400 with field errors). Domain entities guard their own
   invariants as a second line (`DomainRuleException`).
4. **DELETE deactivates** (`Activo = 0`), it never deletes rows: owner decision in the brief
   ("no se borran físicamente") and the database denies `DELETE` to `InventarioApi`. Deleting an
   inactive item again is a no-op (204). `PUT` can reactivate (`isActive: true`).
   A category with active products cannot be deactivated (409).
5. **Movements**: `POST /api/inventory-movements` with `type` = `Entry` | `Exit` | `Adjustment`
   (English contract, mapped to `ENTRADA`/`SALIDA`/`AJUSTE`). It calls `sp_RegistrarMovimiento`
   through Dapper, so the row lock, the stock rules and the kárdex stay in one place (the database).
6. **Status codes**: 400 invalid request, 404 resource in the URL not found, 409 uniqueness or state
   conflict (duplicate SKU/name, category with active products), 422 business rule (inactive
   product or category, missing category in the body, insufficient stock). All errors are
   `application/problem+json` with **Spanish** `title`/`detail` (user-facing text); everything else
   is English.
7. **Configuration from environment variables**: `INVENTARIO_DB_CONNECTION` (required, the API
   refuses to start without it). No connection string in `appsettings.json`.
8. **Clean Code rules are enforced by tests** where a machine can check them: no blank line inside
   code except one before `return`, one type per file, no commented-out code, no Spanish words in
   comments. The rest (naming, ≤ 25-line single-purpose methods, objects as parameters) by review.
9. **Tests**: written before the code they prove (TDD). Unit tests use NSubstitute fakes. Integration
   tests start their own SQL Server container (random port), run `database/scripts`, and call the
   API as `InventarioApi` through `WebApplicationFactory`, with unique SKUs/names per test.

10. **Block-scoped namespaces in the API projects** (`.editorconfig`, scoped section). The
    formatter that `validate` runs forces a blank line after a file-scoped `namespace X;`, which
    would break rule 2 in every file; block-scoped namespaces need no blank line.
11. **Dates are UTC** in every response (EF value converter): the database stores `SYSUTCDATETIME()`.

## Endpoints

| Method | Route | Result |
| --- | --- | --- |
| GET | `/api/categories?includeInactive=` | 200 list |
| GET | `/api/categories/{id}` | 200 / 404 |
| POST | `/api/categories` | 201 + Location / 400 / 409 |
| PUT | `/api/categories/{id}` | 200 / 400 / 404 / 409 |
| DELETE | `/api/categories/{id}` | 204 (deactivates) / 404 / 409 |
| GET | `/api/products?page=&pageSize=&categoryId=&search=&includeInactive=&belowMinimumStock=` | 200 page |
| GET | `/api/products/{id}` | 200 / 404 |
| POST | `/api/products` | 201 / 400 / 409 / 422 |
| PUT | `/api/products/{id}` | 200 / 400 / 404 / 409 / 422 |
| DELETE | `/api/products/{id}` | 204 (deactivates) / 404 |
| GET | `/api/products/{id}/movements` | 200 kárdex (chronological) / 404 |
| POST | `/api/inventory-movements` | 201 / 400 / 404 / 422 |
| GET | `/api/inventory-movements/{id}` | 200 / 404 |

## Out of scope

Authentication/authorization (brief: no users or login), several warehouses, editing or deleting
movements, a Docker image for the API (it runs with `dotnet run`).
