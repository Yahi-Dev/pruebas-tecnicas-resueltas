# PARA USAR ESTE ARCHIVO
# Qué hace: imagen de la API en dos etapas: compila con la imagen del SDK y corre con la de aspnet (más liviana).
# Dónde va: raíz de 09-api-nivel-produccion (el contexto del build es esta carpeta, junto al .dockerignore).
# Depende de: src/Cuentas.Api. Se usa desde docker-compose.yml; solo: docker build -t cuentas-api .

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# PASO 1: primero solo el .csproj y el restore, así Docker reutiliza esta capa si solo cambió el código.
COPY src/Cuentas.Api/Cuentas.Api.csproj src/Cuentas.Api/
RUN dotnet restore src/Cuentas.Api/Cuentas.Api.csproj

# PASO 2: el resto del código y publish.
# SIN ESTO NO FUNCIONA: sin el .dockerignore se copian bin/ y obj/ de Windows y el publish falla con rutas como C:\Users\...
COPY src/Cuentas.Api/ src/Cuentas.Api/
RUN dotnet publish src/Cuentas.Api/Cuentas.Api.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app
COPY --from=build /app/publish .

# OJO: desde .NET 8 la imagen escucha en el puerto 8080 (no en el 80) y trae el usuario "app" sin permisos de root.
# Serilog escribe en logs/, así que esa carpeta tiene que ser del usuario app.
RUN mkdir -p /app/logs && chown app /app/logs
USER app
EXPOSE 8080
ENTRYPOINT ["dotnet", "Cuentas.Api.dll"]
