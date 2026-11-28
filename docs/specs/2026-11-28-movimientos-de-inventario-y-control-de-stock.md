# Movimientos de inventario y control de stock (`movimientos-stock`)

Built on top of `catalogo-docker` (branch `factory/base-levantable-con-catalogo-de-productos`,
not merged yet). Range `200–299` in `database/scripts` and `database/tests`.

## Goal

Every stock change is a row in `MovimientosInventario`, written only by `sp_RegistrarMovimiento`,
which updates `Productos.StockActual` in the same transaction with the product row locked.
`vw_StockActual` and `vw_Kardex` give the API the current stock and the history. Sample movements
bring the sample products from 0 to a coherent stock. `dotnet test` proves entries raise the stock,
exits lower it, adjustments add or subtract, an exit larger than the stock fails without changes,
and the kárdex squares with the current stock.

## Decisions (and why)

1. **Scripts**:
   | File | Does |
   | --- | --- |
   | `200_TablaMovimientosInventario.sql` | Table, constraints, index `(ProductoId, Fecha)`. |
   | `210_RegistrarMovimiento.sql` | `CREATE OR ALTER PROCEDURE dbo.sp_RegistrarMovimiento`. |
   | `220_VistaStockActual.sql` | `CREATE OR ALTER VIEW dbo.vw_StockActual`. |
   | `230_VistaKardex.sql` | `CREATE OR ALTER VIEW dbo.vw_Kardex`. |
   | `250_DatosEjemploMovimientos.sql` | 27 sample movements, through the procedure. |

2. **Table** exactly as the brief, constraints named: `PK_MovimientosInventario`,
   `FK_MovimientosInventario_Productos` (`NO ACTION`), `CK_MovimientosInventario_Tipo` (binary
   compare, so only upper case `ENTRADA`/`SALIDA`/`AJUSTE`), `CK_MovimientosInventario_Cantidad`
   (`> 0` for ENTRADA/SALIDA, `<> 0` for AJUSTE), `CK_MovimientosInventario_StockResultante`
   (`>= 0`), `DF_MovimientosInventario_Fecha`, index `IX_MovimientosInventario_ProductoId_Fecha`.
   One extra CHECK, `CK_MovimientosInventario_Cuadre`: `StockResultante = StockAnterior ± Cantidad`.
   *Why:* the kárdex must square; the database refuses an inconsistent row even if someone with
   more rights than the API inserts by hand.

3. **`sp_RegistrarMovimiento`** `(@ProductoId, @Tipo, @Cantidad, @Motivo = NULL, @Referencia = NULL,
   @Usuario = NULL, @MovimientoId BIGINT OUTPUT, @StockResultante INT OUTPUT)`:
   - `@Tipo` is trimmed and upper-cased (`' entrada '` works, it is stored as `ENTRADA`).
   - Reads the product `WITH (UPDLOCK, ROWLOCK)` inside the transaction, so two movements of the
     same product run one after the other; different products do not block each other.
   - Updates `StockActual` and `FechaModificacion`, inserts the movement, commits.
   - Clear errors (Spanish messages), numbers `52001–52006`: invalid type, invalid quantity,
     product missing, product inactive, insufficient stock, stock above `INT` max.
   - `SET XACT_ABORT ON`. If the caller already has a transaction, the procedure joins it and
     never commits or rolls it back; on error the caller's transaction is doomed and the caller
     rolls back. *Why:* no `@@TRANCOUNT` mismatch (error 266), and all-or-nothing for the caller.
   - No result set, only OUTPUT parameters. *Why:* the seed script runs it through sqlcmd and
     the API reads output parameters easily.

4. **`vw_StockActual`**: one row per product (active and inactive, with `Activo`), with
   `ProductoId, SKU, NombreProducto, CategoriaId, NombreCategoria, PrecioUnitario, StockActual,
   StockMinimo, BajoStockMinimo, Activo`. `BajoStockMinimo = 1` when `StockActual < StockMinimo`.
   *Why `<`:* "bajo el mínimo" means below it; with `<=` every product with minimum 0 and stock 0
   would be flagged. Kept in the view's header comment.

5. **`vw_Kardex`**: one row per movement with product SKU and name, `Fecha, Tipo, Cantidad,
   Variacion` (signed: negative for SALIDA), `StockAnterior, StockResultante, Motivo, Referencia,
   Usuario` and `Secuencia` (1, 2, 3… per product ordered by `Fecha, MovimientoId`). Views cannot
   `ORDER BY`; the API orders by `ProductoId, Secuencia`.

6. **Sample movements**: an ENTRADA for each of the 20 products, 5 SALIDAs, 2 AJUSTEs (one each
   sign), all with `Usuario = 'datos-ejemplo'` and `Referencia = 'EJEMPLO-NNN'`. Each one is
   registered with the procedure only if its reference does not exist yet (idempotent, and the
   stock is coherent by construction). Four products end below their minimum so the flag shows.

7. **Permissions**: none added. `catalogo-docker` grants `SELECT` and `EXECUTE` on schema `dbo`
   and denies `DELETE`; the API runs the procedure (ownership chaining writes the tables) and
   reads the views, but cannot insert movements directly. (Later owner decision: the API may
   insert and update the catalog, except `Productos.StockActual`; see `190_UsuarioAplicacion.sql`.)

## Tests

- `database/tests/200_TablaMovimientosInventario.sql` — structure, constraints, index; bad rows refused.
- `database/tests/210_RegistrarMovimiento.sql` — ENTRADA/SALIDA/AJUSTE± change the stock (rolled back);
  every error number; failing calls leave stock and movements unchanged.
- `database/tests/220_VistaStockActual.sql` — one row per product, values and flag.
- `database/tests/230_VistaKardex.sql` — per product, last `StockResultante` = `StockActual`,
  each `StockAnterior` = previous `StockResultante`, sum of `Variacion` squares; also after new movements.
- `database/tests/240_DatosEjemploMovimientos.sql` — 27 seed movements, no duplicates, every product has one.
- `tests/InventarioDb.Tests/MovimientosStock/` — the API user runs the procedure and reads the views but
  cannot insert/delete movements; an exit larger than the stock fails with 52005 and changes nothing;
  20 concurrent exits of 1 over a stock of 10: exactly 10 succeed, stock ends at 0, kárdex squares.

## Out of scope

Several warehouses, purchases/sales, deleting or editing movements, procedures to edit the catalog.
