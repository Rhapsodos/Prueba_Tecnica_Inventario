# database/

- `scripts/` — T-SQL that builds the database. Run in file-name order, by the compose `init`
  service (sqlcmd) and by `dotnet test` (twice, to prove they can be repeated).
- `tests/` — T-SQL tests. Each file is one test case in `dotnet test` and in `scripts/run-tests.*`;
  a test fails by `THROW`ing.

## Rules

- File names: `NNN_PascalCaseDescription.sql` (three digits, then underscore). A test enforces it.
- Number ranges per feature, so features built at the same time never collide:
  - `000–099` base (this folder's harness)
  - `100–199` `catalogo-docker` (database creation, Categorias, Productos, seed data, app user)
  - `200–299` `movimientos-stock` (MovimientosInventario, sp_RegistrarMovimiento, views, seed movements)
- Every script is **idempotent**: it can run again on an existing database without errors or
  duplicated data (`IF NOT EXISTS`, `CREATE OR ALTER`, `MERGE`, ...).
- Each file runs on its own connection, starting in `master`: put `USE InventarioDB;` at the top
  of any script or test that works on the inventory database.
- Separate batches with `GO` on its own line.
- Names in Spanish, PascalCase (`Productos`, `StockActual`, `FechaCreacion`).
