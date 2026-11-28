# Base levantable con catálogo de productos (`catalogo-docker`)

## Goal

From an empty machine, `docker compose up` starts SQL Server 2022, waits until it is healthy, and a
one-shot `init` service runs every script in `database/scripts` in name order. The scripts create
the `InventarioDB` database (collation `Modern_Spanish_CI_AS`), the `Categorias` and `Productos`
tables exactly as the brief describes them, about 5 categories and 20 products of sample data, and
an application login for the future .NET API with limited permissions. Every script can run again
without errors or duplicate data. Data lives in a named volume, all credentials come from `.env`
(`.env.example` documents them), `dotnet test` proves tables, columns, constraints, data and
permissions exist, and the README explains how to start the database and connect from .NET.

## Decisions (and why)

These become part of the brain. Later features (`movimientos-stock` first) build on them.

1. **Script files, range `100–199`** (from `database/README.md`):
   | File | Does |
   | --- | --- |
   | `100_CrearBaseDeDatos.sql` | `CREATE DATABASE InventarioDB COLLATE Modern_Spanish_CI_AS` if it does not exist (runs in `master`). |
   | `110_TablaCategorias.sql` | `Categorias` table. |
   | `120_TablaProductos.sql` | `Productos` table and its indexes. |
   | `150_DatosEjemploCategorias.sql` | 5 sample categories. |
   | `160_DatosEjemploProductos.sql` | 20 sample products. |
   | `190_UsuarioAplicacion.sql` | Login, user and role for the API. |
   Gaps leave room for later catalog scripts without renumbering.
   *Why:* the base already fixed the range and the `NNN_PascalCase.sql` rule (a test enforces it).

2. **Tables are created with `IF OBJECT_ID(N'dbo.X', N'U') IS NULL CREATE TABLE ...`**, with every
   constraint **named explicitly** so tests and later migrations can find them:
   - `Categorias`: `PK_Categorias`, `UQ_Categorias_Nombre`, `DF_Categorias_Activo`,
     `DF_Categorias_FechaCreacion`.
   - `Productos`: `PK_Productos`, `UQ_Productos_SKU`, `FK_Productos_Categorias`
     (`ON DELETE NO ACTION`), `CK_Productos_PrecioUnitario` (`>= 0`), `CK_Productos_StockActual`
     (`>= 0`), `CK_Productos_StockMinimo` (`>= 0`), `DF_Productos_StockActual` (0),
     `DF_Productos_StockMinimo` (0), `DF_Productos_Activo` (1), `DF_Productos_FechaCreacion`
     (`SYSUTCDATETIME()`); indexes `IX_Productos_Nombre` and `IX_Productos_CategoriaId`
     (non-clustered, each created in its own `IF NOT EXISTS (sys.indexes)` block).
   Columns, types, lengths and nullability are exactly those in the brief; nothing else is added.
   *Why:* named constraints make tests stable and error messages readable; `NO ACTION` follows the
   brief's owner decision "no physical deletes, FKs block deleting rows with history".

3. **`FechaModificacion` stays `NULL` on insert; no trigger fills it.** Whoever updates a row
   (the API or a procedure) sets it. *Why:* the brief only defines the column; a trigger is a
   behaviour nobody asked for.

4. **Database creation keeps an existing database as is.** If `InventarioDB` already exists, `100`
   does nothing (it does not change or check the collation). *Why:* idempotency and the persistent
   volume; to start over, `docker compose down -v`.

5. **Sample data is insert-only by natural key.** `MERGE ... WHEN NOT MATCHED THEN INSERT` on
   `Categorias.Nombre` and `Productos.SKU`; there is no `WHEN MATCHED UPDATE`. Products look up
   their category by name, never by a hard-coded `Id`. *Why:* re-running `docker compose up` must
   never undo changes made later (stock moved by `movimientos-stock`, edits by the API).

6. **Sample products start with `StockActual = 0`.** Stock is meant to come from movements, so the
   `movimientos-stock` feature seeds `ENTRADA` movements and its kárdex squares with the stock by
   construction. Some products get `StockMinimo > 0` so the low-stock flag has something to show.
   *Why:* a non-zero stock with no movement behind it would break "el kárdex cuadra con el stock".

7. **Sample content** (Spanish, clearly fictitious, prices are illustrative only): categories
   `Electrónica`, `Papelería`, `Limpieza`, `Herramientas`, `Alimentos`, each with a short
   description; 4 products per category, SKUs `CAT-NNN` style (e.g. `ELE-001`, `PAP-001`,
   `LIM-001`, `HER-001`, `ALI-001`), all `Activo = 1`, positive `PrecioUnitario` with 2 decimals.
   Include at least one name with accents/ñ (e.g. `Cuaderno de 100 hojas`, `Extensión eléctrica`,
   `Piña en almíbar`) so the collation and `NVARCHAR` are exercised. Files are saved as UTF-8 and
   every literal uses `N'...'`.

8. **Application access** (`190_UsuarioAplicacion.sql`):
   - SQL login and database user named `InventarioApi`, `DEFAULT_DATABASE = InventarioDB`,
     `CHECK_POLICY = ON`. Its password is the sqlcmd variable `$(APP_DB_PASSWORD)`, read from `.env`.
   - Created with dynamic SQL (`QUOTENAME(@clave, '''')`) because `CREATE LOGIN` does not take a
     variable. If the login already exists, `ALTER LOGIN ... WITH PASSWORD` so `.env` stays the
     single source of the password.
   - Database role `RolApiInventario`, with `InventarioApi` as member:
     `GRANT SELECT ON SCHEMA::dbo`, `GRANT EXECUTE ON SCHEMA::dbo`, `DENY DELETE ON SCHEMA::dbo`.
     Owner decision (2026-11-28, see "Decisions for the owner"): also `GRANT INSERT` on
     `Categorias` and `Productos`, and `GRANT UPDATE` on their editable columns only (not
     `StockActual`, `Id`, `FechaCreacion`). No `ALTER` or DDL rights.
   *Why:* schema-level grants also cover the views and procedures that `movimientos-stock` adds
   later (`vw_StockActual`, `vw_Kardex`, `sp_RegistrarMovimiento`), without that feature touching
   permissions; procedures still write through ownership chaining. The explicit `DENY DELETE` is
   the brief's "sin borrar" in one visible line. The comment at the top of this script records the
   owner decision.

9. **sqlcmd variables in the C# runner.** `SqlScriptRunner.RunFileAsync` / `RunFolderAsync` get an
   optional `IReadOnlyDictionary<string, string>? variables` parameter that replaces `$(NAME)` for
   the given names only (anything else is left untouched). `SqlServerFixture` generates a random
   policy-compliant password per run (e.g. `"Api_" + Guid.NewGuid().ToString("N") + "9!"`), passes
   it as `APP_DB_PASSWORD`, and exposes `AppConnectionString` (InventarioApi to InventarioDB, built
   with `SqlConnectionStringBuilder` from `ConnectionString`). Existing callers keep working.
   *Why:* the same script must run under sqlcmd (compose) and SqlClient (tests); a test password
   is never stored anywhere. Only scripts may use `$(...)`; files in `database/tests` must not,
   because `scripts/run-tests.*` run them through sqlcmd without variables.

10. **Compose** (`docker-compose.yml`, additive to the base `db` service):
    - `db`: named volume `inventario-datos:/var/opt/mssql`; healthcheck
      `/opt/mssql-tools18/bin/sqlcmd -C -S localhost -U sa -P "$$MSSQL_SA_PASSWORD" -b -Q "SELECT 1"`
      (`interval: 10s`, `timeout: 5s`, `retries: 12`, `start_period: 20s`). `$$` so the container
      expands it, not compose.
    - `init`: same image `mcr.microsoft.com/mssql/server:2022-latest` (it already ships
      `mssql-tools18`, so no second image), `depends_on: db: condition: service_healthy`,
      `restart: "no"`, mounts `./database:/database:ro`, env `MSSQL_SA_PASSWORD` and
      `APP_DB_PASSWORD`, `entrypoint: ["/bin/bash", "/database/init.sh"]`.
    - `database/init.sh` (LF, enforced by `.gitattributes`): `set -euo pipefail`, loops over
      `/database/scripts/*.sql` in sorted order, runs each with
      `sqlcmd -S db -U sa -P "$MSSQL_SA_PASSWORD" -C -b -I -i "$f" -v APP_DB_PASSWORD="$APP_DB_PASSWORD"`,
      prints `OK <file>` per script and finally `InventarioDB lista.`; any failure exits non-zero.
    - `APP_DB_PASSWORD` uses `${APP_DB_PASSWORD:?Set APP_DB_PASSWORD in .env (copy .env.example)}`
      like the sa password. The header comment of the file is updated (it says this feature adds them).
    *Why:* the brief's stack names a `db` + `init` service with sqlcmd; `service_healthy` is what
    makes "runs in order once the server is ready" reliable.

11. **`.env.example`** adds `APP_DB_PASSWORD=Cambia_Esta_Clave_Api_123` with a comment: same policy
    as sa, and no `'`, `"` or `$` in either password (they break sqlcmd/compose quoting).

12. **README** gets a Spanish section "Levantar la base y conectarse" (additive, under Quick start):
    steps (`cp .env.example .env`, edit passwords, `docker compose up -d`, check
    `docker compose logs init` ends in `InventarioDB lista.`), how to find the port
    (`docker compose port db 1433` when `PORT=0`), reset (`docker compose down -v`), what was
    created (tables, sample data, user `InventarioApi` and its permissions), and a .NET example:
    `Server=localhost,14330;Database=InventarioDB;User Id=InventarioApi;Password=<APP_DB_PASSWORD>;Encrypt=True;TrustServerCertificate=True`
    with a short `Microsoft.Data.SqlClient` snippet and the advice to keep it in user-secrets or
    environment variables, not in `appsettings.json` committed to git. `TrustServerCertificate`
    is marked as local-only (the container uses a self-signed certificate).

13. **Tests live in** `database/tests/1NN_*.sql` (T-SQL, fail by `THROW 50xxx`) and
    `tests/InventarioDb.Tests/CatalogoDocker/` (C#). Tests that write data do it inside
    `BEGIN TRAN ... ROLLBACK` (T-SQL) or restore what they changed (C#), because the database is
    shared by the whole run. No test binds a fixed port.

## Tasks

Each task ends with the test that proves it; the validate command must pass at the end.

1. **Runner variables.** Add the optional `variables` parameter to `SqlScriptRunner` and the
   random `APP_DB_PASSWORD` + `AppConnectionString` to `SqlServerFixture` (decision 9).
   *Test:* `CatalogoDocker/SqlVariablesTests.cs` — unit tests (no database) of the substitution
   helper: a known `$(APP_DB_PASSWORD)` is replaced, an unknown `$(OTRA)` is left as is, a script
   without variables is unchanged.

2. **Database.** `100_CrearBaseDeDatos.sql`.
   *Test:* `database/tests/100_BaseDeDatos.sql` — `DB_ID(N'InventarioDB')` is not null and
   `DATABASEPROPERTYEX(N'InventarioDB', 'Collation') = 'Modern_Spanish_CI_AS'`.

3. **Categorias.** `110_TablaCategorias.sql`.
   *Test:* `database/tests/110_TablaCategorias.sql` — every column exists with the exact type,
   length (`max_length` is bytes: 200/1000 for NVARCHAR(100)/(500)), nullability and identity;
   PK on `Id`; unique on `Nombre`; defaults `((1))` and `(sysutcdatetime())` by name; no extra
   columns (count = 6).

4. **Productos.** `120_TablaProductos.sql`.
   *Test:* `database/tests/120_TablaProductos.sql` — exact columns (count = 11), types
   (`DECIMAL(18,2)` precision/scale), nullability, identity; PK, `UQ_Productos_SKU`,
   `FK_Productos_Categorias` pointing to `Categorias(Id)` with `NO_ACTION` delete; the three CHECKs
   and four defaults by name; `IX_Productos_Nombre` on `Nombre` and `IX_Productos_CategoriaId` on
   `CategoriaId`.

5. **Constraints really reject bad data.**
   *Test:* `database/tests/130_RestriccionesCatalogo.sql` — inside a transaction that is rolled
   back, with `TRY/CATCH`, each of these must fail with the expected error number: negative
   `PrecioUnitario`, `StockActual` and `StockMinimo` (547); unknown `CategoriaId` (547); duplicate
   `SKU` and duplicate category `Nombre` (2627); `NULL` in a `NOT NULL` column (515); deleting a
   category that has products (547). A valid insert with only required columns gets
   `StockActual = 0`, `StockMinimo = 0`, `Activo = 1` and a `FechaCreacion` within the last minute.
   Uniqueness is case-insensitive (`'electrónica'` duplicates `'Electrónica'`) thanks to the collation.

6. **Sample data.** `150_DatosEjemploCategorias.sql`, `160_DatosEjemploProductos.sql` (decisions 5–7).
   *Test:* `database/tests/140_DatosEjemplo.sql` — exactly 5 categories and 20 products after the
   double run (no duplicates); every category has at least one product; all sample rows active;
   all `StockActual = 0`; at least one `StockMinimo > 0`; one name with `ñ` reads back intact.
   *Test:* `CatalogoDocker/DatosEjemploTests.cs` — change one sample product's `Descripcion`,
   run `database/scripts` again, assert the change survived, then restore it.

7. **Application user.** `190_UsuarioAplicacion.sql` (decision 8).
   *Test:* `database/tests/150_UsuarioAplicacion.sql` — login and user `InventarioApi` exist, user
   is a member of `RolApiInventario`; under `EXECUTE AS USER = N'InventarioApi'` (then `REVERT`),
   `HAS_PERMS_BY_NAME` says `SELECT` yes, `EXECUTE` on schema yes, `INSERT` on `dbo.Productos`
   and `dbo.Categorias` yes, `UPDATE` yes on each editable column and no on `StockActual`, `Id`,
   `FechaCreacion`; `DELETE`, `ALTER` on schema and `CREATE TABLE` no; no direct write on
   `MovimientosInventario`.
   *Test:* `CatalogoDocker/UsuarioAplicacionTests.cs` — with `AppConnectionString`: connecting
   lands in `InventarioDB`; `SELECT COUNT(*) FROM dbo.Productos` returns 20; inserting and
   updating categories and products works (rolled back); `DELETE` throws 229, updating
   `StockActual` or `FechaCreacion` 230, `CREATE TABLE` 262, and none of them change anything.

8. **Compose, init and env.** Decisions 10–11: volume, healthcheck, `init` service,
   `database/init.sh`, `.env.example`.
   *Test:* `CatalogoDocker/ComposeTests.cs` — text checks (no YAML library): compose declares
   services `db` and `init`, the `inventario-datos` volume mounted at `/var/opt/mssql`, a
   `healthcheck`, `condition: service_healthy`, `${MSSQL_SA_PASSWORD` and `${APP_DB_PASSWORD`, and
   contains no literal password from `.env.example`; `database/init.sh` exists, has no `\r`, and
   uses `-b` and `APP_DB_PASSWORD`; `.env.example` defines `PORT`, `MSSQL_SA_PASSWORD` and
   `APP_DB_PASSWORD`; `.gitignore` ignores `.env`.
   *Manual check:* acceptance criteria 1–4 below (compose is not run by `dotnet test`).

9. **README.** Decision 12.
   *Test:* `CatalogoDocker/ReadmeTests.cs` — README contains `docker compose up`,
   `docker compose down -v`, `InventarioApi`, `Database=InventarioDB` and `APP_DB_PASSWORD`.

10. **Validate.** Run the validate command; all green.

## Acceptance criteria (by hand)

1. With no volume (`docker compose down -v`), `cp .env.example .env` then `docker compose up -d`:
   `docker compose ps -a` shows `db` healthy and `init` exited with code 0;
   `docker compose logs init` lists `OK` for each `1NN_*.sql` and ends with `InventarioDB lista.`
2. Running `docker compose up -d` again (or `docker compose run --rm init`) also exits 0 and the
   counts are still 5 categories and 20 products.
3. `docker compose down` then `up -d`: data is still there (volume). `down -v` removes it.
4. Removing `APP_DB_PASSWORD` from `.env` makes `docker compose up` stop with the clear
   "Set APP_DB_PASSWORD in .env" message.
5. From a .NET app or any SQL client, the README's connection string with `InventarioApi` connects,
   `SELECT * FROM dbo.Productos` returns 20 rows with their categories, and a `DELETE` is refused.
6. `scripts/run-tests.sh` (or `.ps1`) against the running stack prints `PASS` for every file.
7. `dotnet test InventarioDb.sln` passes with Docker running; the validate command passes.

## What it touches

- **Database:** yes — creates the database, two tables, sample data, a login, a user and a role.
- **Auth:** yes, at database level only — a SQL login with limited permissions; credentials in `.env`.
- Payments: no. Public API: no (the REST API is a later stage). UI: no.

## Out of scope

- `MovimientosInventario`, `sp_RegistrarMovimiento`, `vw_StockActual`, `vw_Kardex` and sample
  movements (feature `movimientos-stock`).
- Stored procedures to create or edit categories and products; the REST API itself.
- Triggers, auditing, or filling `FechaModificacion` automatically.
- Migrating existing databases (changing collation or columns of a database that already exists).
- Several warehouses, users/roles/login tables, purchases, sales, invoicing, cloud deployment,
  backups (brief's out of scope).
- Changes to `docs/index.html` or the design tokens.

## Decisions for the owner

- **Can the API write to the catalog tables directly (add and edit products and categories)?**
  *Decided by the owner (2026-11-28):* yes. `INSERT` on `Categorias` and `Productos`, `UPDATE`
  on their editable columns; still no `DELETE`. `StockActual` is left out of the `UPDATE` grant
  and `MovimientosInventario` gets no direct write, so stock only changes through
  `sp_RegistrarMovimiento` and the kárdex keeps squaring. Kept in the comment and the last
  `GRANT` block of `database/scripts/190_UsuarioAplicacion.sql`; the brief records it too.
  Since column-level `DENY` does not exist for `INSERT`, the trigger
  `TR_Productos_StockInicialCero` (`130_StockInicialProductos.sql`, error 52010) makes every new
  product start with `StockActual = 0`; tested by `database/tests/160_StockInicialProductos.sql`.
  This replaces "no triggers" in Out of scope for this one rule.
