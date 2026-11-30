# Inventario API image: built with the .NET 10 SDK, run on the ASP.NET Core 10 runtime as the
# non-root "app" user. Configuration comes from environment variables (see docker-compose.yml).
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /source
COPY global.json Directory.Build.props Directory.Packages.props .editorconfig ./
COPY src/Inventario.Domain/Inventario.Domain.csproj src/Inventario.Domain/packages.lock.json src/Inventario.Domain/
COPY src/Inventario.Application/Inventario.Application.csproj src/Inventario.Application/packages.lock.json src/Inventario.Application/
COPY src/Inventario.Infrastructure/Inventario.Infrastructure.csproj src/Inventario.Infrastructure/packages.lock.json src/Inventario.Infrastructure/
COPY src/Inventario.Api/Inventario.Api.csproj src/Inventario.Api/packages.lock.json src/Inventario.Api/
RUN dotnet restore src/Inventario.Api/Inventario.Api.csproj --locked-mode
COPY src/ src/
RUN dotnet publish src/Inventario.Api/Inventario.Api.csproj --configuration Release --no-restore --output /app

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
COPY --from=build /app ./
USER $APP_UID
ENTRYPOINT ["dotnet", "Inventario.Api.dll"]
