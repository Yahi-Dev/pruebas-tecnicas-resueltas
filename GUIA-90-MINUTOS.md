# Guía para una prueba técnica de 90 minutos

Regla de oro: **mejor algo pequeño que compila, funciona, tiene tests y está explicado, que algo grande a medias.**

## Antes de empezar

- Tener a mano el link del repo y [00-chuleta/CHULETA.md](00-chuleta/CHULETA.md).
- Probar en la máquina de la prueba: `dotnet --list-sdks` (necesito 8.0.x), `git --version`, que abra Visual Studio o VS Code.
- Si no hay internet para restaurar NuGet: ver [01-plantilla-base/PASOS-RAPIDOS.md](01-plantilla-base/PASOS-RAPIDOS.md), sección "Sin internet".

## Plan minuto a minuto (prueba de construir algo)

### Minutos 0-10: entender bien el enunciado

- Leerlo completo **dos veces**. Subrayar sustantivos (entidades: Cliente, Cuenta, Préstamo) y verbos (crear, listar, transferir, validar).
- Anotar en un papel o en el README:
  - Entidades y sus campos.
  - Endpoints o pantallas que piden.
  - Reglas de negocio y validaciones (saldo no negativo, monto > 0, cédula válida...).
  - Qué se entrega (repo, zip, README) y restricciones (SQL Server obligatorio, framework, tiempo).
- Preguntar dudas al evaluador. Preguntas que siempre sirven:
  - ¿Puedo usar SQLite o InMemory, o tiene que ser SQL Server?
  - ¿Qué pesa más: que esté completo o el diseño y la calidad?
  - ¿Esperan tests? ¿Frontend? ¿Autenticación?
  - Reglas ambiguas: ¿una cuenta puede quedar en negativo? ¿cuántos decimales? ¿una sola moneda?
  - ¿Cómo entrego? ¿Puedo consultar documentación?
- Escribir el alcance mínimo en 5 viñetas. Eso es lo que **sí o sí** se entrega.

### Minutos 10-15: clonar la plantilla y correrla

```bash
git clone https://github.com/Yahi-Dev/pruebas-tecnicas-resueltas.git
cd pruebas-tecnicas-resueltas/01-plantilla-base
dotnet test
dotnet run --project src/Api
```

- Copiar la carpeta `01-plantilla-base` a la carpeta de la prueba y renombrar la solución (pasos exactos en [PASOS-RAPIDOS.md](01-plantilla-base/PASOS-RAPIDOS.md)).
- Abrir Swagger (`http://localhost:5010/swagger`), probar un GET y hacer el primer commit.

### Minutos 15-60: lo que piden

- Por cada entidad: `./nueva-entidad.ps1 Cuenta` → ajustar campos donde dice `CAMBIA AQUÍ` → reglas del validador → lógica de negocio en el servicio.
- Endpoints: probar cada uno en Swagger apenas se termina, no todos al final.
- Commit cada vez que algo funciona ("agrega CRUD de cuentas", "agrega transferencia").
- **Chequeo en el minuto 45**: ¿llego con lo obligatorio? Si no, recortar ya (ver "Si me trabo").

### Minutos 60-75: tests de lo principal y validaciones

- Tests del servicio: el caso feliz y los 2-3 errores más importantes (copiar el patrón de `ProductoServiceTests`).
- Revisar validaciones y códigos HTTP: 201 al crear, 204 al actualizar o borrar, 400 datos inválidos, 404 no existe, 409 duplicado o concurrencia.

### Minutos 75-85: README con decisiones

- Copiar [README-PLANTILLA.md](01-plantilla-base/README-PLANTILLA.md) y llenar: qué hice, cómo correrlo, decisiones de arquitectura, supuestos y qué haría con más tiempo.

### Minutos 85-90: revisar y entregar

- [ ] `dotnet build` sin errores.
- [ ] `dotnet test` en verde.
- [ ] Correrlo una vez más y probar el flujo principal en Swagger.
- [ ] `git status`: nada de bin/, obj/, .vs/, *.db ni secretos.
- [ ] Commit final y push (o zip, si así lo piden).

## Plan alternativo según el tipo de prueba

### Arreglar código existente

| Minutos | Qué hago |
|---|---|
| 0-10 | Compilar y correr tal cual. Leer el enunciado y correr los tests que traiga. |
| 10-20 | Reproducir cada fallo reportado. Leer los warnings del compilador (CS4014 falta await, CS1998 async sin await, CS8602 posible null). Revisar Program.cs (registros de DI y su ciclo de vida, orden de middlewares) y appsettings. |
| 20-70 | Uno por uno: test que reproduce el fallo → arreglo → test en verde → commit "corrige ...". Lista de sospechosos en [02-arreglar-api-con-errores](02-arreglar-api-con-errores). |
| 70-85 | Tabla en el README: error, síntoma, cómo lo encontré, cómo lo corregí. |
| 85-90 | Build, tests, entregar. |

### Revisar código (code review)

- Primero entender para qué es el cambio. Una lectura completa sin comentar; luego una segunda comentando.
- Orden de gravedad: seguridad → pérdida de dinero o datos → concurrencia → manejo de errores → rendimiento → diseño/SOLID → nombres y estilo.
- Cada comentario: dónde (archivo:línea), qué pasa, por qué importa y una sugerencia concreta.
- Cerrar con lo que está bien y un veredicto. Plantilla en [05-code-review](05-code-review).

### Optimizar consultas

- **Medir antes de tocar**: `SET STATISTICS IO, TIME ON;` + plan de ejecución real (Ctrl+M).
- Buscar: scans en tablas grandes, funciones sobre columnas en el WHERE, `SELECT *`, índices que faltan, Key Lookups, N+1, paginación en memoria.
- Un cambio a la vez, volver a medir y anotar antes/después en una tabla. Ejemplos en [04-optimizacion-consultas](04-optimizacion-consultas).

### Preguntas teóricas o entrevista

- [00-chuleta/CHULETA.md](00-chuleta/CHULETA.md), secciones 10 a 14. Responder corto, con un ejemplo del dominio bancario.

## Si me trabo

**Qué recorto primero** (en este orden):

1. Extras: Docker, caché, versionado, Serilog avanzado, health checks.
2. Capas de más: si el tiempo aprieta, servicio + DbContext directo (sin repositorio) está bien, y lo digo en el README.
3. Endpoints secundarios (PUT y DELETE si no son el centro de la prueba).
4. Tests de integración (me quedo con los unitarios).
5. Frontend bonito: una tabla y un formulario simples bastan.

**Qué nunca dejo sin hacer:**

- Que compile y corra.
- La regla de negocio principal (la transferencia todo o nada, la validación de saldo, el cálculo de la cuota).
- Validaciones básicas y códigos HTTP correctos.
- Al menos 2 o 3 tests de la lógica principal.
- Un README corto con cómo correrlo y mis decisiones.
- Entregar a tiempo.

**Si un error me bloquea**: máximo 5 minutos. Buscar el mensaje en la [chuleta](00-chuleta/CHULETA.md#7-los-15-errores-más-comunes-de-net-y-ef-core) y en la tabla "Si da error" de la carpeta. Si sigue, simplificar (pasar a SQLite o InMemory, quitar la parte que falla) y anotarlo en el README como pendiente.

## SI LA PRUEBA PIDE... VE A...

| Si la prueba pide... | Ve a... |
|---|---|
| Crear una API REST con CRUD desde cero | [01-plantilla-base](01-plantilla-base) |
| Agregar una entidad nueva en 1 minuto | [01-plantilla-base](01-plantilla-base) → `nueva-entidad.ps1` |
| Manejo de errores, validaciones, patrón Result | [01-plantilla-base](01-plantilla-base) |
| Arreglar los errores de una API existente | [02-arreglar-api-con-errores](02-arreglar-api-con-errores) |
| Depurar microservicios: timeouts, reintentos, circuit breaker, mensajes duplicados, correlation ID | [03-microservicios-debug](03-microservicios-debug) |
| RabbitMQ o colas de mensajes | [03-microservicios-debug](03-microservicios-debug) |
| Optimizar una consulta lenta, índices, plan de ejecución | [04-optimizacion-consultas](04-optimizacion-consultas) |
| N+1, AsNoTracking, paginación con EF Core | [04-optimizacion-consultas](04-optimizacion-consultas) |
| Revisar un pull request o código ajeno | [05-code-review](05-code-review) |
| Un frontend en Angular | [06-plantilla-angular](06-plantilla-angular) |
| Explicar o aplicar SOLID | [07-solid-antes-y-despues](07-solid-antes-y-despues) |
| Transferencia entre cuentas, transacciones, concurrencia, RowVersion | [08-transferencia-entre-cuentas](08-transferencia-entre-cuentas) |
| Logs, health checks, caché, rate limiting, versionado, paginación, Docker | [09-api-nivel-produccion](09-api-nivel-produccion) |
| Consultas SQL: JOIN, GROUP BY, CTE, funciones de ventana, top N por grupo, duplicados | [10-sql-consultas](10-sql-consultas) |
| Stored procedure con transacción, vista, trigger de auditoría | [10-sql-consultas](10-sql-consultas) |
| Diferencias entre SQL Server y Oracle | [10-sql-consultas](10-sql-consultas) |
| Diseñar una base de datos, diagrama entidad-relación, normalización | [11-diseno-base-de-datos](11-diseno-base-de-datos) |
| Algoritmos o katas (FizzBuzz, palíndromo, Two Sum, Fibonacci...) y Big O | [12-algoritmos-csharp](12-algoritmos-csharp) |
| Ejercicios de LINQ | [13-linq-ejercicios](13-linq-ejercicios) |
| ADO.NET, Dapper, stored procedures desde C# | [14-dapper-y-ado-net](14-dapper-y-ado-net) |
| Consumir una API externa (HttpClient, Polly, caché) | [15-consumir-api-externa](15-consumir-api-externa) |
| Servicio SOAP, WCF, WSDL | [16-servicio-soap](16-servicio-soap) |
| CRUD con vistas (MVC, Razor) | [17-mvc-razor-crud](17-mvc-razor-crud) |
| Reporte en Excel o PDF, estado de cuenta | [18-reportes-excel-pdf](18-reportes-excel-pdf) |
| Conciliación bancaria, comparar dos archivos | [19-conciliacion-bancaria](19-conciliacion-bancaria) |
| Proceso programado, job nocturno, intereses diarios, préstamos vencidos | [20-procesos-programados](20-procesos-programados) |
| CQRS, MediatR, pipeline behaviors | [21-cqrs-mediatr](21-cqrs-mediatr) |
| Patrones de diseño (Strategy, Factory, Builder, Decorator, Adapter, Observer...) | [22-patrones-de-diseno](22-patrones-de-diseno) |
| Clean Architecture, separar en capas | [23-clean-architecture](23-clean-architecture) |
| DDD, value objects, domain events, invariantes | [24-ddd-dominio-rico](24-ddd-dominio-rico) |
| Tests unitarios, Moq, tests de integración | [25-testing-completo](25-testing-completo) |
| Login, JWT, roles, endpoints protegidos | [26-auth-jwt](26-auth-jwt) |
| Validar cédula dominicana | [27-validador-cedula-dominicana](27-validador-cedula-dominicana) |
| Cuota de préstamo, tabla de amortización | [28-calculadora-prestamos](28-calculadora-prestamos) |
| Procesar un archivo CSV o plano | [29-procesar-archivo-csv](29-procesar-archivo-csv) |
| Un frontend en React | [30-react-consumo-api](30-react-consumo-api) |
| Preguntas teóricas (REST, DI, middleware, ACID, aislamiento) | [00-chuleta](00-chuleta/CHULETA.md#12-preguntas-teóricas-típicas) |
| Cómo diagnosticar un problema en producción | [00-chuleta](00-chuleta/CHULETA.md#13-cómo-diagnosticar-un-problema) |
