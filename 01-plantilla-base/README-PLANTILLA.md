# [Nombre de la solución]

<!-- CAMBIA AQUÍ: copia este archivo como README.md de la entrega y llena todo lo que está entre [corchetes]. Borra lo que no aplique. -->

[Una o dos frases: qué problema resuelve. Ej.: "API REST para administrar cuentas bancarias y transferencias entre ellas, con validaciones de saldo y control de concurrencia."]

## Cómo correrlo

**Requisitos:** .NET 8 SDK. [SQL Server o LocalDB solo si se usa el proveedor `SqlServer`.]

```bash
dotnet test                       # [N] pruebas
dotnet run --project src/Api      # Swagger en http://localhost:5010/swagger
```

La base de datos se elige en `src/Api/appsettings.json` → `BaseDeDatos:Proveedor`:

- `Sqlite` (por defecto): no necesita instalar nada.
- `SqlServer`: ajustar `ConnectionStrings:SqlServer`; las migraciones se aplican al arrancar.

## Endpoints

| Método | Ruta | Qué hace | Respuestas |
|---|---|---|---|
| GET | `/api/[recurso]` | [Lista ...] | 200 |
| GET | `/api/[recurso]/{id}` | [Obtiene ...] | 200, 404 |
| POST | `/api/[recurso]` | [Crea ...] | 201, 400, 409 |
| PUT | `/api/[recurso]/{id}` | [Actualiza ...] | 204, 400, 404 |
| DELETE | `/api/[recurso]/{id}` | [Elimina ...] | 204, 404 |

## Decisiones de diseño

- **Capas** (Domain, Application, Infrastructure, Api): la lógica de negocio no depende de EF Core ni de ASP.NET, por eso se prueba sin base de datos.
- **Patrón Result**: los errores esperados (validación, no encontrado, conflicto) no son excepciones; el controller los traduce a 400 / 404 / 409 con ProblemDetails.
- **Validaciones** con FluentValidation: [reglas principales].
- **Errores inesperados**: manejador global que los registra con Serilog y responde 500 sin exponer detalles internos.
- [Decisión propia de la prueba. Ej.: "La transferencia usa una transacción de base de datos para que débito y crédito se apliquen juntos o ninguno."]
- [Ej.: "Concurrencia optimista con RowVersion: si dos operaciones cambian la misma cuenta, la segunda recibe 409."]

## Supuestos

- [Ej.: "Una sola moneda (DOP) y montos con dos decimales."]
- [Ej.: "Una cuenta no puede quedar con saldo negativo."]
- [Ej.: "No se pidió autenticación, así que no se incluyó."]

## Pruebas

- **Unitarias**: [qué cubren. Ej.: "servicio de cuentas: creación válida, datos inválidos, duplicados, saldo insuficiente".]
- **Integración**: [Ej.: "la API completa en memoria con WebApplicationFactory: códigos 201, 400, 404 y 409".]

## Qué haría con más tiempo

- [Ej.: autenticación con JWT y roles.]
- [Ej.: paginación y filtros en los listados.]
- [Ej.: más pruebas de integración contra SQL Server real (Testcontainers).]
- [Ej.: Docker y docker-compose con SQL Server; pipeline de CI que corra los tests.]
