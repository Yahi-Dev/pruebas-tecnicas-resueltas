# Pasos rápidos: de cero a trabajando en 5 minutos

Todos los comandos se corren desde la carpeta de la solución (donde está el `.sln`).

## 1. Clonar y copiar la plantilla

```powershell
git clone https://github.com/Yahi-Dev/pruebas-tecnicas-resueltas.git
# CAMBIA AQUÍ: C:\prueba\MiSolucion es la carpeta donde vas a entregar
Copy-Item -Recurse pruebas-tecnicas-resueltas\01-plantilla-base C:\prueba\MiSolucion
cd C:\prueba\MiSolucion
```

```bash
# Git Bash / Linux / Mac
cp -r pruebas-tecnicas-resueltas/01-plantilla-base ~/prueba/MiSolucion && cd ~/prueba/MiSolucion
```

## 2. Renombrar la solución

Los proyectos se llaman `Api`, `Application`, `Domain`, `Infrastructure` y `Tests`, así que los namespaces no cambian: solo se renombra el `.sln`.

```powershell
Rename-Item PlantillaBase.sln MiSolucion.sln      # Git Bash: mv PlantillaBase.sln MiSolucion.sln
```

Opcional: título de Swagger en `src/Api/Program.cs` (`CAMBIA AQUÍ: título`) y nombre de la base en `appsettings.json`.

## 3. Restaurar, compilar y probar

```bash
dotnet restore
dotnet build
dotnet test                       # 12 tests en verde
```

## 4. Correr y probar a mano

```bash
dotnet run --project src/Api      # abre http://localhost:5010/swagger
```

- En Swagger: `GET /api/productos` → 3 productos de ejemplo.
- O abre `src/Api/Api.http` en Visual Studio o VS Code (REST Client) y dale a "Send Request".
- `dotnet watch --project src/Api` recarga solo al guardar.

## 5. Crear la primera entidad de la prueba

```powershell
powershell -ExecutionPolicy Bypass -File .\nueva-entidad.ps1 Cuenta
# plural a mano cuando no es +s / +es:  .\nueva-entidad.ps1 Transaccion Transacciones
dotnet build ; dotnet test
```

Luego buscar `CAMBIA AQUÍ` en los archivos nuevos y ajustar los campos.

## 6. Pasar a SQL Server (si la prueba lo pide)

1. En `src/Api/appsettings.json`: `"Proveedor": "SqlServer"` y la cadena `ConnectionStrings:SqlServer`.
   - LocalDB: `Server=(localdb)\\MSSQLLocalDB;Database=MiSolucion;Trusted_Connection=True;TrustServerCertificate=True`
   - SQL Server con usuario: `Server=localhost,1433;Database=MiSolucion;User Id=sa;Password=TuClave;TrustServerCertificate=True`
2. Herramienta de EF (una vez por máquina): `dotnet tool install --global dotnet-ef --version 8.0.34`
3. Si agregaste entidades: `dotnet ef migrations add AgregaCuenta -p src/Infrastructure -s src/Api -o Persistence/Migrations`
4. `dotnet build` y `dotnet run --project src/Api`: la app aplica las migraciones sola al arrancar (`Migrate()`).

OJO: las migraciones de la carpeta `Persistence/Migrations` son para SQL Server. Con Sqlite o InMemory no se usan (las tablas se crean con `EnsureCreated`).

## 7. Sin internet para restaurar NuGet

**Plan A: usar la caché de la máquina.** Si en esa PC ya se restauraron estos paquetes alguna vez, están en `%USERPROFILE%\.nuget\packages`:

```powershell
dotnet nuget locals global-packages --list          # muestra la ruta de la caché
dotnet restore --source "$env:USERPROFILE\.nuget\packages"
```

**Plan B: llevar los paquetes en una USB.** En una PC con internet: `dotnet restore` de esta plantilla y copiar la carpeta de la caché (o solo las carpetas de los paquetes del proyecto). En la PC de la prueba:

```powershell
dotnet restore --source D:\paquetes
```

O dejarlo fijo con un `nuget.config` junto al `.sln`:

```xml
<?xml version="1.0" encoding="utf-8"?>
<configuration>
  <packageSources>
    <clear />
    <add key="local" value="D:\paquetes" />
  </packageSources>
</configuration>
```

**Plan C: sin paquetes.** `dotnet new webapi` ya trae referencia a Swashbuckle (necesita restaurar), pero `dotnet new web` no usa paquetes externos: ASP.NET Core, inyección de dependencias, logging y `System.Text.Json` vienen con el SDK. Sin EF Core, guarda los datos en un repositorio en memoria (`ConcurrentDictionary<int, Cuenta>`) detrás de la misma interfaz `ICuentaRepository` y explícalo en el README: cambiar a EF Core después es solo otra implementación del repositorio.

## 8. Antes de entregar

```bash
dotnet build
dotnet test
git status        # sin bin/, obj/, .vs/, app.db ni logs/
```

Copiar [README-PLANTILLA.md](README-PLANTILLA.md) como `README.md` de la entrega y llenarlo.
