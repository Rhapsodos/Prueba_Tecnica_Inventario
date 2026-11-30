# Inventario: base de datos y API REST

Sistema de inventario de productos, categorías y movimientos (entradas, salidas y ajustes):
una base SQL Server 2022 y una API REST en .NET 10 protegida con OAuth2, todo dockerizado y
listo para levantar con **un solo comando**.

Qué se acordó y por qué: [docs/brief.md](docs/brief.md). Decisiones de diseño por feature:
[docs/specs/](docs/specs/).

## Contenido

1. [Arquitectura](#arquitectura)
2. [Requisitos](#requisitos)
3. [Inicio rápido](#inicio-rápido)
4. [Configuración (.env)](#configuración-env)
5. [Autenticación OAuth2](#autenticación-oauth2)
6. [Documentación con Swagger](#documentación-con-swagger)
7. [Endpoints](#endpoints)
8. [Ejecutar la API sin Docker](#ejecutar-la-api-sin-docker)
9. [La base de datos](#la-base-de-datos)
10. [Pruebas y cobertura](#pruebas-y-cobertura)
11. [Estructura del repositorio](#estructura-del-repositorio)
12. [Problemas comunes](#problemas-comunes)

## Arquitectura

```
                 token (client credentials)
   cliente ───────────────────────────────▶ keycloak :8081   servidor de autorización OAuth2
      │                                        ▲             realm "inventario" (keycloak/)
      │ Bearer <token>                         │ claves públicas (JWKS)
      ▼                                        │
   api :5080  ── valida el token (emisor, audiencia, firma, vigencia, scopes)
      │            lecturas: EF Core   ·   escrituras: Dapper + sp_RegistrarMovimiento
      ▼
   db :14330  SQL Server 2022 (InventarioDB) ◀── init: crea esquema, datos y usuario (una vez)
```

| Servicio | Qué hace |
| --- | --- |
| `db` | SQL Server 2022. Los datos viven en el volumen `inventario-datos`. |
| `init` | Se ejecuta una vez: corre `database/scripts/*.sql` (idempotentes) y termina. |
| `keycloak` | Servidor de autorización OAuth2. Importa el realm `inventario` con sus clientes y scopes. |
| `api` | La API REST (imagen construida con el `Dockerfile`). Arranca cuando `init` terminó bien y `keycloak` está sano. |

La API sigue una arquitectura por capas con **CQRS**: los comandos (crear, actualizar, desactivar,
registrar movimiento) pasan por validadores y reglas de negocio y escriben con **Dapper**; las
consultas leen con **Entity Framework Core** sin seguimiento de cambios. Se conecta a la base como
`InventarioApi`, un usuario con permisos limitados (nunca como `sa`).

```
src/Inventario.Domain          entidades con sus reglas (Category, Product, InventoryMovement)
src/Inventario.Application     comandos, consultas, validadores (FluentValidation), reglas de negocio
src/Inventario.Infrastructure  lecturas con EF Core, escrituras con Dapper, traducción de errores SQL
src/Inventario.Api             controladores, OAuth2, Swagger, errores ProblemDetails en español
```

## Requisitos

- **Docker** (Docker Desktop en Windows/macOS) con unos 4 GB de memoria libres.
- Para desarrollar o correr las pruebas: **.NET 10 SDK** o superior.
- Puertos libres en tu máquina: `5080` (API), `8081` (Keycloak) y `14330` (SQL Server).
  Se cambian en `.env`.

## Inicio rápido

```bash
cp .env.example .env            # en PowerShell: Copy-Item .env.example .env
docker compose up --build -d    # base + init + Keycloak + API
docker compose ps -a            # db y keycloak "healthy", init "Exited (0)", api "Up"
```

La primera vez tarda unos minutos (descarga las imágenes y compila la API). Después:

- API y Swagger UI: <http://localhost:5080/swagger>
- Salud de la API (sin token): <http://localhost:5080/health>
- Consola de Keycloak: <http://localhost:8081/admin> (usuario `admin`, contraseña `KEYCLOAK_ADMIN_PASSWORD`)

Prueba rápida de punta a punta (bash o Git Bash):

```bash
source .env
TOKEN=$(curl -s -X POST http://localhost:8081/realms/inventario/protocol/openid-connect/token \
  -d grant_type=client_credentials -d client_id=inventario-client -d client_secret=$INVENTARIO_CLIENT_SECRET \
  | sed -E 's/.*"access_token":"([^"]+)".*/\1/')
curl -H "Authorization: Bearer $TOKEN" http://localhost:5080/api/products
```

Para detener todo: `docker compose down` (los datos se conservan). Para empezar de cero:
`docker compose down -v` (borra el volumen de la base).

## Configuración (.env)

Toda la configuración sale de variables de entorno; los secretos viven solo en `.env`, que
**no se sube a git**. `.env.example` trae valores de ejemplo: **cámbialos** fuera de tu máquina.

| Variable | Para qué | Por defecto |
| --- | --- | --- |
| `PORT` | Puerto de SQL Server en tu máquina (`0` = uno libre) | `14330` |
| `MSSQL_SA_PASSWORD` | Contraseña de `sa` (solo la usa `init`) | — |
| `APP_DB_PASSWORD` | Contraseña del usuario `InventarioApi` con el que se conecta la API | — |
| `API_PORT` | Puerto de la API en tu máquina | `5080` |
| `KEYCLOAK_PORT` | Puerto de Keycloak. Forma parte del emisor de los tokens: **debe ser fijo** | `8081` |
| `KEYCLOAK_ADMIN_PASSWORD` | Contraseña del usuario `admin` de Keycloak | — |
| `INVENTARIO_CLIENT_SECRET` | Secreto del cliente OAuth2 `inventario-client` (lectura y escritura) | — |
| `INVENTARIO_READER_SECRET` | Secreto del cliente OAuth2 `inventario-reader` (solo lectura) | — |

Las contraseñas de SQL Server necesitan 8 o más caracteres con mayúscula, minúscula, número y
símbolo. En ninguna uses `'`, `"`, `$` ni `;` (rompen sqlcmd, compose o la cadena de conexión).

Dentro del contenedor, la API se configura con estas variables (compose las arma a partir de `.env`):

| Variable de la API | Obligatoria | Significado |
| --- | --- | --- |
| `INVENTARIO_DB_CONNECTION` | sí | Cadena de conexión a `InventarioDB` como `InventarioApi` |
| `INVENTARIO_AUTH_AUTHORITY` | sí | Emisor OAuth2 (`http://localhost:8081/realms/inventario`) |
| `INVENTARIO_AUTH_AUDIENCE` | sí | Audiencia que deben traer los tokens (`inventario-api`) |
| `INVENTARIO_AUTH_METADATA_ADDRESS` | no | URL interna del documento de descubrimiento (en Docker, `http://keycloak:8080/...`) |
| `INVENTARIO_AUTH_TOKEN_URL` | no | URL del token que muestra Swagger (por defecto, la de Keycloak bajo el emisor) |
| `INVENTARIO_AUTH_REQUIRE_HTTPS` | no | `false` solo en local, porque Keycloak corre en http |

Si falta una variable obligatoria, la API **no arranca** y el log dice cuál es.

## Autenticación OAuth2

La API es un **servidor de recursos OAuth2**: todos los endpoints (salvo `/health`) exigen un
token de acceso JWT en la cabecera `Authorization: Bearer <token>`. La API valida el emisor, la
audiencia `inventario-api`, la firma (con las claves públicas de Keycloak) y la vigencia; nunca
emite tokens. Los tokens duran 15 minutos.

Se usa el flujo **client credentials** (máquina a máquina). El realm trae dos clientes:

| Cliente | Scopes | Puede |
| --- | --- | --- |
| `inventario-client` | `inventario.read` `inventario.write` | todo |
| `inventario-reader` | `inventario.read` | solo `GET` |

| Operación | Scopes necesarios | Sin token | Sin el scope |
| --- | --- | --- | --- |
| `GET` | `inventario.read` | 401 | 403 |
| `POST`, `PUT`, `DELETE` | `inventario.read` y `inventario.write` | 401 | 403 |

### Pedir un token

PowerShell:

```powershell
$secret = (Select-String -Path .env -Pattern '^INVENTARIO_CLIENT_SECRET=(.*)').Matches.Groups[1].Value
$token = (Invoke-RestMethod -Method Post -Uri http://localhost:8081/realms/inventario/protocol/openid-connect/token `
  -Body @{ grant_type = 'client_credentials'; client_id = 'inventario-client'; client_secret = $secret }).access_token
Invoke-RestMethod -Uri http://localhost:5080/api/categories -Headers @{ Authorization = "Bearer $token" }
```

curl:

```bash
curl -X POST http://localhost:8081/realms/inventario/protocol/openid-connect/token \
  -d grant_type=client_credentials -d client_id=inventario-client -d client_secret=<INVENTARIO_CLIENT_SECRET>
```

La respuesta trae `access_token`, `expires_in` (900) y `scope`. Las respuestas 401 y 403 son
`application/problem+json` con un mensaje en español.

Para usar otro servidor OAuth2/OIDC basta con cambiar `INVENTARIO_AUTH_AUTHORITY`,
`INVENTARIO_AUTH_AUDIENCE` y, si hace falta, `INVENTARIO_AUTH_METADATA_ADDRESS`: la API no depende de Keycloak.

## Documentación con Swagger

En <http://localhost:5080/swagger> está la documentación interactiva: cada endpoint con su
descripción, sus parámetros, los cuerpos de ejemplo y **todos** sus códigos de respuesta (también
401 y 403). El documento OpenAPI está en `/swagger/v1/swagger.json`.

Para probar desde Swagger UI:

1. Pulsa **Authorize**.
2. En `oauth2 (OAuth2, clientCredentials)` escribe `client_id` = `inventario-client` y como
   `client_secret` el valor de `INVENTARIO_CLIENT_SECRET` de tu `.env`. Marca los scopes.
3. **Authorize** → **Close**. Swagger pide el token a Keycloak y lo envía en cada petición.
4. Abre un endpoint, **Try it out** → **Execute**.

`src/Inventario.Api/Inventario.Api.http` tiene peticiones de ejemplo para Visual Studio / VS Code
(pega un token en la variable `@token`).

## Endpoints

| Método | Ruta | Respuestas |
| --- | --- | --- |
| GET | `/api/categories?includeInactive=` | 200 lista |
| GET | `/api/categories/{id}` | 200 / 404 |
| POST | `/api/categories` | 201 / 400 / 409 |
| PUT | `/api/categories/{id}` | 200 / 400 / 404 / 409 |
| DELETE | `/api/categories/{id}` | 204 (la desactiva) / 404 / 409 |
| GET | `/api/products?page=&pageSize=&categoryId=&search=&includeInactive=&belowMinimumStock=` | 200 página |
| GET | `/api/products/{id}` | 200 / 404 |
| POST | `/api/products` | 201 / 400 / 409 / 422 |
| PUT | `/api/products/{id}` | 200 / 400 / 404 / 409 / 422 |
| DELETE | `/api/products/{id}` | 204 (lo desactiva) / 404 |
| GET | `/api/products/{id}/movements` | 200 kárdex en orden cronológico / 404 |
| POST | `/api/inventory-movements` | 201 / 400 / 404 / 422 |
| GET | `/api/inventory-movements/{id}` | 200 / 404 |
| GET | `/health` | 200 (sin token) |

Todos, menos `/health`, responden además 401 (sin token o token inválido) y 403 (falta un scope).

Ejemplos de cuerpos:

```json
POST /api/categories
{ "name": "Jardinería", "description": "Plantas y macetas" }

POST /api/products
{ "sku": "JAR-001", "name": "Maceta de barro", "categoryId": 6, "unitPrice": 59.90, "minimumStock": 5 }

POST /api/inventory-movements
{ "productId": 21, "type": "Entry", "quantity": 12, "reason": "Compra", "reference": "OC-77", "user": "ana" }
```

- **DELETE no borra**: desactiva (`isActive: false`). `PUT` con `isActive: true` reactiva. Una
  categoría con productos activos no se puede desactivar (409).
- **Productos**: el SKU se guarda en mayúsculas y es único; todo producto nuevo empieza con stock 0.
- **Movimientos**: `type` es `Entry`, `Exit` o `Adjustment` (el ajuste suma o resta según el signo
  de `quantity`). El stock solo cambia por aquí: `sp_RegistrarMovimiento` bloquea la fila del
  producto (dos movimientos simultáneos no se pisan) y rechaza dejar el stock negativo (422).
- **Errores**: `application/problem+json` con `title` y `detail` en español; los 400 traen
  `errors` por campo. 400 solicitud inválida · 401 sin token · 403 sin permiso · 404 no existe ·
  409 duplicado o conflicto · 422 regla de negocio.
- Las fechas van en UTC (`...Z`).

## Ejecutar la API sin Docker

Útil para depurar. Levanta solo la base y Keycloak, y corre la API con `dotnet run`:

```bash
docker compose up -d db init keycloak
```

PowerShell:

```powershell
$env:INVENTARIO_DB_CONNECTION = "Server=localhost,14330;Database=InventarioDB;User Id=InventarioApi;Password=<APP_DB_PASSWORD>;Encrypt=True;TrustServerCertificate=True"
$env:INVENTARIO_AUTH_AUTHORITY = "http://localhost:8081/realms/inventario"
$env:INVENTARIO_AUTH_AUDIENCE = "inventario-api"
$env:INVENTARIO_AUTH_REQUIRE_HTTPS = "false"
dotnet run --project src/Inventario.Api      # http://localhost:5080/swagger
```

bash:

```bash
export INVENTARIO_DB_CONNECTION="Server=localhost,14330;Database=InventarioDB;User Id=InventarioApi;Password=<APP_DB_PASSWORD>;Encrypt=True;TrustServerCertificate=True"
export INVENTARIO_AUTH_AUTHORITY=http://localhost:8081/realms/inventario INVENTARIO_AUTH_AUDIENCE=inventario-api INVENTARIO_AUTH_REQUIRE_HTTPS=false
dotnet run --project src/Inventario.Api
```

`TrustServerCertificate=True` es **solo para local** (el contenedor usa un certificado
autofirmado). Guarda la cadena en variables de entorno o user-secrets, nunca en un archivo subido a git.

## La base de datos

`init` crea, con scripts numerados e idempotentes (`database/scripts/`):

- Base `InventarioDB` (collation `Modern_Spanish_CI_AS`).
- Tablas `Categorias`, `Productos` y `MovimientosInventario`, con claves, índices y restricciones
  con nombre. Un trigger obliga a que todo producto nuevo empiece con `StockActual = 0` (error 52010).
- Procedimiento `sp_RegistrarMovimiento` y vistas `vw_StockActual` (con la marca `BajoStockMinimo`)
  y `vw_Kardex` (historial por producto).
- Datos de ejemplo: 5 categorías, 20 productos y 27 movimientos que les dan stock.
- Login y usuario `InventarioApi` (rol `RolApiInventario`): lee tablas y vistas, ejecuta
  procedimientos, inserta y actualiza categorías y productos; **no** puede borrar, cambiar
  `StockActual` directamente ni cambiar el esquema. Su contraseña es `APP_DB_PASSWORD`.

Volver a correr `init` (`docker compose run --rm init`) no duplica ni pisa datos.
`docker compose logs init` termina con `InventarioDB lista.`

Conectarse con cualquier cliente SQL (Azure Data Studio, SSMS, sqlcmd):

```text
Server=localhost,14330;Database=InventarioDB;User Id=InventarioApi;Password=<APP_DB_PASSWORD>;Encrypt=True;TrustServerCertificate=True
```

Errores del procedimiento `sp_RegistrarMovimiento` (la API los convierte en 404/422):

| Error | Cuándo |
| --- | --- |
| 52001 | Tipo distinto de ENTRADA, SALIDA o AJUSTE |
| 52002 | Cantidad ≤ 0 en ENTRADA/SALIDA, o 0 en AJUSTE |
| 52003 | El producto no existe |
| 52004 | El producto está inactivo |
| 52005 | Stock insuficiente: el movimiento lo dejaría negativo (no se guarda nada) |
| 52006 | El stock superaría el máximo de `INT` |
| 52010 | Se insertó un producto con `StockActual` distinto de 0 |

Si vas a usar EF Core para **escribir** en `Productos`, declara su trigger
(`t.HasTrigger("TR_Productos_StockInicialCero")`): SQL Server no acepta `INSERT ... OUTPUT` en una
tabla con triggers. (Esta API escribe con Dapper y no lo necesita.)

## Pruebas y cobertura

| Proyecto | Qué prueba | Docker |
| --- | --- | --- |
| `tests/Inventario.UnitTests` | Dominio, validadores, handlers de comandos, reglas de negocio, traducción de errores (SQL → aplicación → HTTP), scopes OAuth2, configuración, filtro de Swagger y reglas de Clean Code | no |
| `tests/Inventario.IntegrationTests` | La API completa sobre un SQL Server real en contenedor: CRUD, movimientos, kárdex, errores, autenticación (401/403, tokens vencidos, otra audiencia u otra firma), documento Swagger, arranque sin configuración, archivos de despliegue | sí |
| `tests/InventarioDb.Tests` | La base: esquema, restricciones, permisos, procedimiento, concurrencia, kárdex, datos de ejemplo y las pruebas T-SQL de `database/tests` | sí |

Las pruebas de integración levantan su propio SQL Server con Testcontainers en un **puerto
aleatorio** y construyen la base con los mismos scripts; firman sus propios tokens con una clave de
prueba, así que **no necesitan Keycloak ni el stack de compose**.

```bash
dotnet restore InventarioDb.sln --locked-mode
dotnet test tests/Inventario.UnitTests            # rápidas, sin Docker
dotnet test InventarioDb.sln                      # todas (Docker encendido)
```

Validación completa (formato, compilación con analizadores como errores y todas las pruebas):

```bash
dotnet format InventarioDb.sln --verify-no-changes && dotnet build InventarioDb.sln --no-restore && dotnet test InventarioDb.sln --no-build
```

Las pruebas T-SQL también se pueden correr contra el stack levantado: `scripts/run-tests.sh` o
`scripts/run-tests.ps1`.

### Cobertura

Con [coverlet](https://github.com/coverlet-coverage/coverlet) y
[ReportGenerator](https://reportgenerator.io/) (herramienta local del repo):

```bash
dotnet tool restore
dotnet test tests/Inventario.UnitTests --settings coverage.runsettings --collect "XPlat Code Coverage" --results-directory TestResults/unit
dotnet test tests/Inventario.IntegrationTests --settings coverage.runsettings --collect "XPlat Code Coverage" --results-directory TestResults/integration
dotnet tool run reportgenerator "-reports:TestResults/**/coverage.cobertura.xml" "-targetdir:TestResults/report" "-reporttypes:Html;TextSummary"
```

Abre `TestResults/report/index.html`. Cobertura medida del código de `src/`:

| Ensamblado | Solo unitarias | Unitarias + integración |
| --- | --- | --- |
| `Inventario.Domain` | 88 % | 88 % |
| `Inventario.Application` | 75,5 % | 93,5 % |
| `Inventario.Infrastructure` | 10,2 % (son los adaptadores EF/Dapper: se prueban contra SQL Server real) | 98,2 % |
| `Inventario.Api` | 45,6 % | 99,2 % |
| **Total (líneas)** | 48,7 % | **96 %** |
| **Total (ramas)** | 78,2 % | **94,3 %** |

Las unitarias cubren la lógica (dominio, reglas, validación, mapeo de errores y seguridad); las
de integración cubren los adaptadores contra la base real.

## Estructura del repositorio

```
docker-compose.yml           db + init + keycloak + api (un solo comando)
Dockerfile                   imagen de la API (compila con el SDK, corre como usuario sin privilegios)
.env.example                 variables y secretos de ejemplo; copiar a .env
keycloak/realm-inventario.json  realm OAuth2: clientes, scopes y audiencia
database/scripts/            T-SQL numerado e idempotente que crea la base
database/tests/              pruebas T-SQL
src/                         la API (Domain, Application, Infrastructure, Api)
tests/                       pruebas unitarias, de integración y de la base
coverage.runsettings         qué mide la cobertura
docs/brief.md, docs/specs/   lo acordado y las decisiones de cada feature
```

Reglas de código de la API (brief): todo en inglés salvo los mensajes al usuario; sin líneas en
blanco dentro del código salvo antes de cada `return`; un tipo por archivo; sin código comentado;
configuración desde variables de entorno. `tests/Inventario.UnitTests/CleanCode` las comprueba en
cada `dotnet test`. Por eso los proyectos de la API usan namespaces con llaves.

## Problemas comunes

- **Un puerto está ocupado** (`bind: address already in use`): cambia `API_PORT`, `KEYCLOAK_PORT`
  o `PORT` en `.env` y vuelve a ejecutar `docker compose up -d`.
- **La API quedó en otro puerto del que pusiste en `.env`**: las variables de tu terminal
  tienen prioridad sobre `.env`. Revisa con `echo $API_PORT` (bash) o `$env:API_PORT` (PowerShell)
  y bórrala (`unset API_PORT` / `Remove-Item Env:API_PORT`).
- **401 con un token recién pedido**: el token se pidió a otra URL que la del emisor. Pídelo siempre
  a `http://localhost:${KEYCLOAK_PORT}` y no cambies `KEYCLOAK_PORT` sin recrear la API
  (`docker compose up -d --force-recreate api`).
- **`init` muestra "Esperando a que las bases de datos terminen de iniciar"**: tras un reinicio
  brusco, SQL Server recupera las bases; `init` espera solo y sigue.
- **`curl` en Windows rechaza acentos** ("El valor no tiene el formato esperado"): `curl.exe`
  convierte los argumentos al código de página de Windows. Escribe el cuerpo en un archivo UTF-8 y
  envíalo con `--data-binary @cuerpo.json`, o usa PowerShell/Swagger.
- **Docker se queda sin memoria**: SQL Server y Keycloak juntos usan ~1,6 GB. Cierra otras
  aplicaciones o sube la memoria de Docker Desktop (Settings → Resources).
- **Empezar de cero**: `docker compose down -v` y luego `docker compose up --build -d`.
