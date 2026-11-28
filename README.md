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

Validate everything (format, build, tests):

```bash
dotnet format InventarioDb.sln --verify-no-changes && dotnet build InventarioDb.sln --no-restore && dotnet test InventarioDb.sln --no-build
```
