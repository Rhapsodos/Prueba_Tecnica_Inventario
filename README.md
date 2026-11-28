# Base de Datos de Inventario

Base de datos SQL Server dockerizada para gestionar productos, categorías y movimientos de inventario, lista para que una API REST en .NET la consuma.

Desarrolladores .NET que van a construir una API REST de inventario y necesitan un esquema sólido, consistente y fácil de levantar en local con un solo comando.

What it does and how it was decided: [docs/brief.md](docs/brief.md).

## Quick start

Requirements: Docker and the .NET 10 SDK (or newer).

```bash
cp .env.example .env          # set MSSQL_SA_PASSWORD and PORT
docker compose up             # SQL Server 2022 on localhost:$PORT
dotnet restore InventarioDb.sln --locked-mode
dotnet test InventarioDb.sln  # spins up its own isolated SQL Server (random port)
```

## Levantar la base y conectarse

1. Copia la configuración y cambia las contraseñas (8+ caracteres con mayúscula, minúscula,
   número y símbolo; sin `'`, `"` ni `$`):

   ```bash
   cp .env.example .env   # edita MSSQL_SA_PASSWORD y APP_DB_PASSWORD
   ```

2. Levanta SQL Server 2022 y deja que el servicio `init` cree todo:

   ```bash
   docker compose up -d
   docker compose logs init      # termina con "InventarioDB lista."
   ```

   `init` espera a que `db` esté sano (healthcheck) y corre en orden `database/scripts/*.sql`.
   Los scripts se pueden repetir: `docker compose up -d` o `docker compose run --rm init` otra vez
   no duplica ni pisa datos.

3. El puerto en tu máquina es `PORT` de `.env` (14330 por defecto). Con `PORT=0` Docker elige uno
   libre: `docker compose port db 1433`.

4. Los datos viven en el volumen `inventario-datos`: sobreviven a `docker compose down`.
   Para empezar de cero: `docker compose down -v`.

### Qué se crea

- Base `InventarioDB` (collation `Modern_Spanish_CI_AS`).
- Tablas `Categorias` y `Productos`, con claves, índices y restricciones (`database/scripts/1NN_*.sql`).
- Datos de ejemplo: 5 categorías y 20 productos (stock inicial 0).
- Tabla `MovimientosInventario`, procedimiento `sp_RegistrarMovimiento`, vistas `vw_StockActual`
  y `vw_Kardex`, y 27 movimientos de ejemplo que dan stock a los productos
  (`database/scripts/2NN_*.sql`; ver «Movimientos de inventario»).
- Login y usuario `InventarioApi` (rol `RolApiInventario`) para la API: lee tablas y vistas y
  ejecuta procedimientos, inserta y actualiza categorías y productos; **no** puede borrar
  (se desactiva con `Activo = 0`), cambiar `StockActual` directamente (solo con
  `sp_RegistrarMovimiento`) ni cambiar el esquema.
  Su contraseña es `APP_DB_PASSWORD` de `.env`.
- Trigger `TR_Productos_StockInicialCero`: todo producto nuevo empieza con `StockActual = 0`
  (error 52010 si no); su stock llega con una `ENTRADA`.

### Conectarse desde .NET

Cadena de conexión de ejemplo (usuario de la API):

```text
Server=localhost,14330;Database=InventarioDB;User Id=InventarioApi;Password=<APP_DB_PASSWORD>;Encrypt=True;TrustServerCertificate=True
```

```csharp
using Microsoft.Data.SqlClient;

var connectionString = builder.Configuration.GetConnectionString("Inventario");
await using var connection = new SqlConnection(connectionString);
await connection.OpenAsync();
await using var command = new SqlCommand("SELECT COUNT(*) FROM dbo.Productos;", connection);
var total = (int)(await command.ExecuteScalarAsync())!;
```

- Guarda la cadena en user-secrets (`dotnet user-secrets set "ConnectionStrings:Inventario" "..."`)
  o en variables de entorno, nunca en un `appsettings.json` subido a git.
- `TrustServerCertificate=True` es **solo para local**: el contenedor usa un certificado
  autofirmado. En otros entornos usa un certificado válido.
- `Productos` tiene un trigger, así que SQL Server no acepta `INSERT ... OUTPUT` sin `INTO` en
  esa tabla. Con EF Core 7 o posterior, decláralo para que use otra forma de leer el Id:
  `modelBuilder.Entity<Producto>().ToTable("Productos", t => t.HasTrigger("TR_Productos_StockInicialCero"));`
  Con SqlClient, usa `SELECT SCOPE_IDENTITY()` después del `INSERT`.

### Movimientos de inventario

El stock solo cambia con `dbo.sp_RegistrarMovimiento`: guarda el movimiento y actualiza
`Productos.StockActual` en una transacción, con la fila del producto bloqueada.

```sql
DECLARE @id BIGINT, @stock INT;
EXEC dbo.sp_RegistrarMovimiento
    @ProductoId = 1, @Tipo = N'SALIDA', @Cantidad = 3,          -- ENTRADA, SALIDA o AJUSTE (±)
    @Motivo = N'Venta', @Referencia = N'F-1001', @Usuario = N'ana',
    @MovimientoId = @id OUTPUT, @StockResultante = @stock OUTPUT;
```

| Error | Cuándo |
| --- | --- |
| 52001 | Tipo distinto de ENTRADA, SALIDA o AJUSTE |
| 52002 | Cantidad ≤ 0 en ENTRADA/SALIDA, o 0 en AJUSTE |
| 52003 | El producto no existe |
| 52004 | El producto está inactivo |
| 52005 | Stock insuficiente: el movimiento lo dejaría negativo (no se guarda nada) |
| 52006 | El stock superaría el máximo de `INT` |
| 52010 | Se insertó un producto con `StockActual` distinto de 0 (trigger de `Productos`) |

- `vw_StockActual`: stock por producto con su categoría y `BajoStockMinimo`
  (`StockActual < StockMinimo`).
- `vw_Kardex`: historial por producto; ordena con `ORDER BY ProductoId, Secuencia`.

Validate everything (format, build, tests):

```bash
dotnet format InventarioDb.sln --verify-no-changes && dotnet build InventarioDb.sln --no-restore && dotnet test InventarioDb.sln --no-build
```
