# Base de Datos de Inventario

Base de datos SQL Server dockerizada para gestionar productos, categorías y movimientos de inventario, lista para que una API REST en .NET la consuma.

This brief was agreed with the owner before any code existed. It is the source of truth for what
the app is; when something here and the code disagree, ask before changing either.

## Who it is for

Desarrolladores .NET que van a construir una API REST de inventario y necesitan un esquema sólido, consistente y fácil de levantar en local con un solo comando.

## Features

Each one is built separately (some at the same time) and merged into `develop`.

- **Base levantable con catálogo de productos** `catalogo-docker`
  Archivo docker compose con SQL Server 2022 que al ejecutar 'docker compose up' crea la base 'InventarioDB' (collation Modern_Spanish_CI_AS) y corre en orden los scripts de inicialización, que se pueden ejecutar más de una vez sin romper nada. Tiene volumen persistente, healthcheck y credenciales leídas de un archivo .env, con un .env.example de ejemplo. Tabla Categorias: Id INT IDENTITY PK; Nombre NVARCHAR(100) NOT NULL UNIQUE; Descripcion NVARCHAR(500) NULL; Activo BIT NOT NULL DEFAULT 1; FechaCreacion DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(); FechaModificacion DATETIME2 NULL. Tabla Productos: Id INT IDENTITY PK; SKU NVARCHAR(50) NOT NULL UNIQUE; Nombre NVARCHAR(150) NOT NULL con índice; Descripcion NVARCHAR(1000) NULL; CategoriaId INT NOT NULL FK a Categorias con índice; PrecioUnitario DECIMAL(18,2) NOT NULL CHECK >= 0; StockActual INT NOT NULL DEFAULT 0 CHECK >= 0; StockMinimo INT NOT NULL DEFAULT 0 CHECK >= 0; Activo BIT NOT NULL DEFAULT 1; FechaCreacion DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(); FechaModificacion DATETIME2 NULL. Carga datos de ejemplo (unas 5 categorías y unos 20 productos) y crea un usuario de aplicación con permisos limitados para la API (lectura de tablas y vistas, ejecución de procedimientos, sin borrar). Queda terminado cuando, desde cero, 'docker compose up' deja la base lista, 'dotnet test' confirma que las tablas, las columnas, las restricciones y los datos existen, y el README explica cómo levantarla y conectarse desde .NET con una cadena de conexión de ejemplo.
- **Movimientos de inventario y control de stock** `movimientos-stock` _(after: catalogo-docker)_
  Tabla MovimientosInventario: Id BIGINT IDENTITY PK; ProductoId INT NOT NULL FK a Productos; Tipo NVARCHAR(10) NOT NULL CHECK IN ('ENTRADA','SALIDA','AJUSTE'); Cantidad INT NOT NULL (CHECK: > 0 para ENTRADA y SALIDA, <> 0 para AJUSTE, que suma o resta); StockAnterior INT NOT NULL; StockResultante INT NOT NULL CHECK >= 0; Motivo NVARCHAR(250) NULL; Referencia NVARCHAR(100) NULL; Usuario NVARCHAR(100) NULL; Fecha DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(); índice por (ProductoId, Fecha). El procedimiento almacenado 'sp_RegistrarMovimiento' guarda el movimiento y actualiza Productos.StockActual en una sola transacción, con bloqueo de la fila del producto para que dos movimientos simultáneos no se pisen, y rechaza con un error claro una salida o un ajuste que deje el stock negativo, o cualquier movimiento de un producto inactivo o inexistente. Agrega las vistas 'vw_StockActual' (stock por producto con su categoría y una marca de bajo stock mínimo) y 'vw_Kardex' (historial cronológico por producto), además de movimientos de ejemplo coherentes con el stock de los datos de ejemplo. Queda terminado cuando 'dotnet test' demuestra que las entradas suben el stock, las salidas lo bajan, los ajustes suman o restan, una salida mayor al stock falla sin dejar cambios y el kárdex cuadra con el stock actual.
- **API REST de inventario** `api-rest` _(after: catalogo-docker, movimientos-stock; added by the owner 2026-11-29)_
  API REST en .NET 8 o superior sobre la base anterior: CRUD de productos y categorías y un endpoint para registrar movimientos de inventario (entrada/salida). Entity Framework para lecturas y Dapper para escrituras, CQRS, POO, TDD, SOLID y Clean Code. Reglas de Clean Code: código y comentarios 100% en inglés (salvo los mensajes que ve el usuario, en español); sin líneas en blanco entre líneas de código salvo una antes de cada `return`; nombres autodescriptivos; funciones de responsabilidad única (≤ 25 líneas, sin anidar loops o condicionales más de una vez); configuración desde variables de entorno; un archivo por clase o enum; cero código comentado; pasar objetos y no propiedades sueltas como parámetros en lo posible.
- **Seguridad, documentación y despliegue de la API** `api-seguridad-docker` _(after: api-rest; added by the owner 2026-11-29)_
  Proteger los endpoints con autenticación OAuth2; documentarlos con Swagger; dockerizar la API y la base para un despliegue consistente y fácil de configurar, con un docker-compose.yml que levante la aplicación y la base con un solo comando; pruebas unitarias de los componentes críticos con una cobertura de código adecuada; README.md con instrucciones detalladas para configurar, ejecutar y probar la aplicación.

## Design

Sin interfaz visual: es una base de datos. Nombres de tablas y columnas en español, en PascalCase, consistentes y autoexplicativos.

Palette: #1f2937, #3b82f6

Type: No aplica (sin interfaz)

_Chosen by the AI: the owner did not mind._

## Stack

SQL Server 2022 corriendo en Docker, con herramientas y pruebas en .NET (sin Node): se levanta con un comando, se crean las tablas solas y vienen datos de ejemplo para probar.

Technical: SQL Server 2022 (imagen mcr.microsoft.com/mssql/server:2022-latest) con docker compose: servicio db y servicio init con sqlcmd (mssql-tools18) que ejecuta scripts T-SQL numerados e idempotentes desde /database/scripts. Herramientas solo en .NET 10 SDK, sin Node ni npm: solución InventarioDb.sln con un proyecto de pruebas xUnit (tests/InventarioDb.Tests) que usa Testcontainers.MsSql para levantar un SQL Server 2022 aislado en un puerto aleatorio, ejecuta los scripts de /database/scripts dos veces con Microsoft.Data.SqlClient (separando por GO) para comprobar que se pueden repetir, y luego corre las pruebas T-SQL de /database/tests (con THROW si fallan). Validación: 'dotnet format --verify-no-changes' + 'dotnet build' + 'dotnet test'. También se conservan los scripts run-tests (PowerShell y bash) para probar contra el stack levantado. Configuración en .env y documentación en README.md.

## Decisions for the owner

These are the owner's to take. Until they do, the app follows the assumed answer; keep each one in
one obvious place so it is easy to change.

- **¿Se pueden borrar productos o categorías que ya tienen movimientos?** — assumed: No se borran físicamente: se desactivan con el campo Activo = 0, y las claves foráneas impiden borrar registros que tengan historial.
- **¿Las cantidades pueden tener decimales (kilos, litros)?** — assumed: Solo cantidades enteras (unidades).
- **¿Se manejan varias monedas en los precios?** — assumed: Una sola moneda, con DECIMAL(18,2) y sin campo de moneda.
- **¿Cómo funciona un AJUSTE?** — assumed: Suma o resta la cantidad indicada (positiva o negativa, nunca 0), sin dejar nunca el stock negativo.
- **¿Quién registra cada movimiento?** — assumed: Un campo de texto 'Usuario' opcional que llenará la API; no hay tabla de usuarios ni login en la base.
- **¿La API puede insertar o actualizar directamente en el catálogo (categorías y productos)?** — decided by the owner (2026-11-28): sí, inserta y actualiza `Categorias` y `Productos`; sigue sin borrar. `StockActual` solo cambia con `sp_RegistrarMovimiento` y los movimientos no se escriben directamente, para que el kárdex cuadre; todo producto nuevo empieza con `StockActual = 0` (trigger). Kept in `database/scripts/190_UsuarioAplicacion.sql` and `130_StockInicialProductos.sql`.
- **¿Cómo se manejan las contraseñas de la base?** — assumed: La contraseña del usuario sa y la del usuario de la aplicación van en .env, que no se sube al repositorio; solo se versiona .env.example.

## Out of scope

- Usuarios finales, roles y pantallas de login propias: la API se protege con OAuth2 (servidor de autorización externo, Keycloak), sin tablas de usuarios en la base
- Varios almacenes o bodegas
- Usuarios, roles e inicio de sesión
- Compras, ventas, proveedores o facturación
- Despliegue en la nube y respaldos automáticos
