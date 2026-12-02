# Sistema de Inventario — Documento de requisitos (Brief)

| | |
| --- | --- |
| **Proyecto** | Base de datos y API REST de inventario |
| **Versión** | 1.0 |
| **Fecha** | 29 de noviembre de 2026 |
| **Autor** | Luis Hernandez |
| **Estado** | Aprobado |

Este documento define qué debe hacer el sistema y cuándo se considera terminado. Es la referencia
para el diseño (`docs/specs/`), el código y las pruebas: si algo del sistema contradice este
documento, se revisa primero el documento.

## 1. Propósito

Sistema para gestionar productos, categorías y movimientos de inventario (entradas, salidas y
ajustes), compuesto por una base de datos SQL Server y una API REST en .NET protegida con OAuth2,
desplegables en cualquier equipo con un solo comando.

## 2. Usuarios objetivo

Desarrolladores .NET que necesitan un esquema de inventario sólido y consistente, y una API lista
para integrarse con otras aplicaciones, que puedan levantar en local sin configuración manual.

## 3. Alcance funcional

El sistema se construye en cuatro entregas, en este orden; cada una se integra en la rama
`develop` cuando cumple sus criterios de aceptación.

| # | Entrega | Identificador | Depende de |
| --- | --- | --- | --- |
| 3.1 | Base de datos y catálogo de productos | `catalogo-docker` | — |
| 3.2 | Movimientos de inventario y control de stock | `movimientos-stock` | 3.1 |
| 3.3 | API REST de inventario | `api-rest` | 3.1, 3.2 |
| 3.4 | Seguridad, documentación y despliegue | `api-seguridad-docker` | 3.3 |

### 3.1 Base de datos y catálogo de productos

**Objetivo.** Que `docker compose up` cree la base `InventarioDB` (collation
`Modern_Spanish_CI_AS`) y ejecute en orden los scripts de inicialización, que pueden repetirse sin
efectos secundarios.

**Requisitos**

- Contenedor de SQL Server 2022 con volumen persistente y healthcheck.
- Credenciales leídas de un archivo `.env`, con un `.env.example` de referencia.
- Datos de ejemplo: unas 5 categorías y unos 20 productos.
- Usuario de aplicación para la API con permisos limitados (ver decisión 6).

**Modelo de datos — `Categorias`**

| Columna | Tipo | Reglas |
| --- | --- | --- |
| `Id` | `INT IDENTITY` | Clave primaria |
| `Nombre` | `NVARCHAR(100)` | Obligatorio, único |
| `Descripcion` | `NVARCHAR(500)` | Opcional |
| `Activo` | `BIT` | Obligatorio, por defecto 1 |
| `FechaCreacion` | `DATETIME2` | Obligatorio, por defecto `SYSUTCDATETIME()` |
| `FechaModificacion` | `DATETIME2` | Opcional |

**Modelo de datos — `Productos`**

| Columna | Tipo | Reglas |
| --- | --- | --- |
| `Id` | `INT IDENTITY` | Clave primaria |
| `SKU` | `NVARCHAR(50)` | Obligatorio, único |
| `Nombre` | `NVARCHAR(150)` | Obligatorio, con índice |
| `Descripcion` | `NVARCHAR(1000)` | Opcional |
| `CategoriaId` | `INT` | Obligatorio, clave foránea a `Categorias`, con índice |
| `PrecioUnitario` | `DECIMAL(18,2)` | Obligatorio, ≥ 0 |
| `StockActual` | `INT` | Obligatorio, por defecto 0, ≥ 0 |
| `StockMinimo` | `INT` | Obligatorio, por defecto 0, ≥ 0 |
| `Activo` | `BIT` | Obligatorio, por defecto 1 |
| `FechaCreacion` | `DATETIME2` | Obligatorio, por defecto `SYSUTCDATETIME()` |
| `FechaModificacion` | `DATETIME2` | Opcional |

**Criterios de aceptación**

- [x] Desde cero, `docker compose up` deja la base lista.
- [x] `dotnet test` confirma que existen las tablas, las columnas, las restricciones y los datos de ejemplo.
- [x] El README explica cómo levantar la base y conectarse desde .NET, con una cadena de conexión de ejemplo.

### 3.2 Movimientos de inventario y control de stock

**Objetivo.** Registrar cada cambio de stock como un movimiento trazable y mantener
`Productos.StockActual` siempre coherente con el historial.

**Modelo de datos — `MovimientosInventario`**

| Columna | Tipo | Reglas |
| --- | --- | --- |
| `Id` | `BIGINT IDENTITY` | Clave primaria |
| `ProductoId` | `INT` | Obligatorio, clave foránea a `Productos` |
| `Tipo` | `NVARCHAR(10)` | `ENTRADA`, `SALIDA` o `AJUSTE` |
| `Cantidad` | `INT` | > 0 en `ENTRADA` y `SALIDA`; ≠ 0 en `AJUSTE` (ver decisión 4) |
| `StockAnterior` | `INT` | Obligatorio |
| `StockResultante` | `INT` | Obligatorio, ≥ 0 |
| `Motivo` | `NVARCHAR(250)` | Opcional |
| `Referencia` | `NVARCHAR(100)` | Opcional |
| `Usuario` | `NVARCHAR(100)` | Opcional (ver decisión 5) |
| `Fecha` | `DATETIME2` | Obligatorio, por defecto `SYSUTCDATETIME()` |

Índice por (`ProductoId`, `Fecha`).

**Requisitos**

- Procedimiento almacenado `sp_RegistrarMovimiento`: guarda el movimiento y actualiza
  `Productos.StockActual` en una sola transacción, bloqueando la fila del producto para que dos
  movimientos simultáneos no se pisen.
- El procedimiento rechaza, con un error claro, una salida o un ajuste que deje el stock negativo,
  y cualquier movimiento de un producto inactivo o inexistente.
- Vista `vw_StockActual`: stock por producto con su categoría y una marca de stock bajo el mínimo.
- Vista `vw_Kardex`: historial cronológico de movimientos por producto.
- Movimientos de ejemplo coherentes con el stock de los datos de ejemplo.

**Criterios de aceptación** (demostrados con `dotnet test`)

- [x] Las entradas suben el stock y las salidas lo bajan.
- [x] Los ajustes suman o restan.
- [x] Una salida mayor al stock falla sin dejar cambios.
- [x] El kárdex cuadra con el stock actual.

### 3.3 API REST de inventario

**Objetivo.** Exponer el inventario mediante una API REST construida con buenas prácticas de
diseño, sobre la base de datos de las entregas anteriores.

**Requisitos funcionales**

- CRUD de productos y de categorías.
- Endpoint para registrar movimientos de inventario (entradas y salidas).

**Requisitos técnicos**

- .NET 8 o superior.
- Entity Framework para las operaciones de lectura y Dapper para las de escritura.
- Patrón CQRS (Command Query Responsibility Segregation).
- Programación orientada a objetos, TDD, principios SOLID y Clean Code.

**Reglas de Clean Code**

1. Código y comentarios 100 % en inglés, salvo los mensajes que se muestran al usuario.
2. Sin líneas en blanco entre líneas de código, salvo una antes de cada `return`.
3. Nombres de métodos y funciones autodescriptivos, que no requieran un comentario.
4. Funciones con responsabilidad única: máximo 25 líneas y sin anidar loops o condicionales más de una vez.
5. Variables de configuración leídas desde variables de entorno.
6. Un archivo por clase o enum.
7. Cero código comentado.
8. Pasar objetos y no propiedades sueltas como parámetros, en la medida de lo posible.

### 3.4 Seguridad, documentación y despliegue

**Objetivo.** Dejar la API lista para entregarse: protegida, documentada, desplegable con un solo
comando y con pruebas que respalden su calidad.

**Requisitos**

- Endpoints protegidos con autenticación OAuth2.
- Endpoints documentados con Swagger.
- API y base de datos dockerizadas para un despliegue consistente y fácil de configurar.
- Un `docker-compose.yml` que levante la aplicación y la base de datos con un solo comando.
- Pruebas unitarias de los componentes críticos, con una cobertura de código adecuada.
- `README.md` con instrucciones detalladas para configurar, ejecutar y probar la aplicación.

## 4. Requisitos no funcionales

| Área | Requisito |
| --- | --- |
| Seguridad | Acceso a la API solo con token OAuth2; la API se conecta a la base con un usuario de permisos mínimos, nunca como administrador. |
| Configuración | Toda la configuración por variables de entorno; los secretos solo en `.env`, que no se versiona. |
| Fiabilidad | Scripts de base de datos idempotentes; el stock nunca queda negativo ni incoherente con el historial. |
| Calidad | Cada entrega trae sus pruebas; el comando de validación (formato, compilación y pruebas) debe pasar antes de darla por terminada. |
| Portabilidad | Todo el sistema se levanta con Docker en cualquier equipo, sin instalar SQL Server. |

## 5. Arquitectura y tecnologías

| Componente | Tecnología |
| --- | --- |
| Base de datos | SQL Server 2022 en Docker; scripts T-SQL numerados e idempotentes |
| Inicialización | Servicio `init` de Docker Compose con `sqlcmd` |
| API | .NET 10, arquitectura por capas con CQRS (EF Core para lectura, Dapper para escritura) |
| Autenticación | OAuth2 con Keycloak como servidor de autorización |
| Documentación | Swagger / OpenAPI |
| Pruebas | xUnit, Testcontainers (SQL Server aislado en puerto aleatorio), NSubstitute, coverlet |
| Validación | `dotnet format --verify-no-changes`, `dotnet build`, `dotnet test` |

**Convenciones**

- Base de datos: tablas y columnas en español, en PascalCase, consistentes y autoexplicativas.
- API: código en inglés; mensajes al usuario en español; fechas en UTC.

## 6. Decisiones de negocio

| # | Pregunta | Decisión | Estado |
| --- | --- | --- | --- |
| 1 | ¿Se pueden borrar productos o categorías que ya tienen movimientos? | No se borran físicamente: se desactivan con `Activo = 0`, y las claves foráneas impiden borrar registros con historial. | Confirmada |
| 2 | ¿Las cantidades pueden tener decimales (kilos, litros)? | No: solo cantidades enteras (unidades). | Confirmada |
| 3 | ¿Se manejan varias monedas en los precios? | No: una sola moneda, con `DECIMAL(18,2)` y sin campo de moneda. | Confirmada |
| 4 | ¿Cómo funciona un AJUSTE? | Suma o resta la cantidad indicada (positiva o negativa, nunca 0), sin dejar nunca el stock negativo. | Confirmada |
| 5 | ¿Quién registra cada movimiento? | Un campo de texto `Usuario` opcional que llena la API; no hay tabla de usuarios en la base. | Confirmada |
| 6 | ¿Qué puede hacer la API sobre los datos? | Leer, ejecutar procedimientos e insertar y actualizar categorías y productos; no puede borrar. `StockActual` solo cambia mediante `sp_RegistrarMovimiento` y todo producto nuevo empieza con stock 0, para que el kárdex siempre cuadre. | Confirmada |
| 7 | ¿Cómo se manejan las contraseñas y secretos? | En `.env`, que no se sube al repositorio; solo se versiona `.env.example`. | Confirmada |

## 7. Fuera de alcance

- Varios almacenes o bodegas.
- Compras, ventas, proveedores o facturación.
- Gestión propia de usuarios, roles y pantallas de inicio de sesión: la autenticación se delega en
  un servidor OAuth2 externo.
- Despliegue en la nube y respaldos automáticos.
