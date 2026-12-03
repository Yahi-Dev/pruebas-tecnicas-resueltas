# 20 - Procesos programados

## Enunciado
> Un BackgroundService (y un ejemplo con Hangfire) que corre un proceso cada cierto tiempo, por ejemplo calcular intereses diarios o marcar préstamos vencidos, con logs y manejo de errores para que no se caiga el proceso.

API en el puerto 5200 con los dos procesos, cada uno hecho de una forma distinta. 16 tests.

| Proceso | Cómo se programa | Qué hace |
|---|---|---|
| Intereses diarios | `InteresesDiariosWorker`: `BackgroundService` con `PeriodicTimer`, sin librerías. Corre al arrancar y después cada `Intervalo` (30 segundos en el ejemplo para poder verlo). | Suma a cada cuenta de ahorro activa con saldo `saldo × tasa anual / 365`, redondeado a centavos, una sola vez por día. |
| Préstamos vencidos | `PrestamosVencidosJob`: trabajo recurrente de Hangfire con el cron `5 0 * * *` (00:05, hora de Santo Domingo), 3 reintentos y dashboard en `/hangfire`. También se encola a mano con un POST. | Pasa a `Vencido` los préstamos vigentes con saldo cuya fecha de vencimiento ya pasó, con un solo `UPDATE`. |

Lo que tienen en común, que es lo que más se pregunta:
- **No se caen.** El worker atrapa el error de cada ejecución, lo registra y lo intenta de nuevo en la próxima vuelta. El trabajo de Hangfire, al revés, relanza el error a propósito para que Hangfire lo marque como fallido y lo reintente.
- **Son idempotentes.** Correrlos dos veces el mismo día no paga dos veces ni marca dos veces. Los intereses se anotan por cuenta y día en `InteresesAplicados`, con un índice único `(CuentaId, Fecha)`, y los préstamos solo cambian si siguen en `Vigente`.
- **Dejan rastro.** Cada ejecución queda en la tabla `Ejecuciones` (inicio, fin, cuántos procesó y el error, si hubo), además del log. `GET api/procesos/ejecuciones` responde a "¿corrió el proceso de anoche?".
- **El "cuándo" está separado del "qué".** La lógica vive en `CalculadoraIntereses` y `ServicioPrestamos`, que reciben un `TimeProvider`. Los tests usan un reloj fijo y prueban "hoy" y "mañana" sin esperar.

Datos de ejemplo. Se crean al arrancar, con fechas relativas al día de hoy:

| Cuenta | Saldo | Tasa anual | Interés del día |
|---|---|---|---|
| 2000000001 Ana Martínez | 100,000.00 | 2.50 % | 6.85 |
| 2000000002 Luis Rodríguez | 50,000.00 | 3.00 % | 4.11 |
| 2000000003 Carmen Peña | 0.00 | 2.50 % | Nada: no tiene saldo |
| 2000000004 José Fernández | 20,000.00 | 2.50 % | Nada: está inactiva |

| Préstamo | Vence | Saldo pendiente | Después del trabajo |
|---|---|---|---|
| P-0001 María Gómez | Ayer | 150,000.00 | Vencido, 1 día de atraso |
| P-0002 Rosa Castillo | En 15 días | 80,000.00 | Vigente |
| P-0003 Juan Pérez | Hace 10 días | 0.00 (Pagado) | Pagado |
| P-0004 Pedro Almonte | Hace 45 días | 25,000.00 | Vencido, 45 días de atraso |

### BackgroundService, Hangfire u otra cosa
| Opción | Cuándo usarla | Cuándo NO |
|---|---|---|
| `BackgroundService` + `PeriodicTimer` | Algo cada cierto tiempo dentro de la misma API y sin paquetes: refrescar una caché, revisar una cola, los intereses de este ejemplo. | Si hace falta historial, reintentos o un dashboard, o si la API corre en varios servidores: cada servidor lo ejecutaría. |
| Hangfire (gratis; las funciones Pro son de pago) | Horarios con cron, reintentos, trabajos que la API encola ("genera este reporte"), dashboard para ver y relanzar. Con almacenamiento en SQL Server, varios servidores comparten la cola y cada trabajo corre una sola vez. | Para un timer simple, porque agrega una dependencia y sus tablas. |
| Quartz.NET | Calendarios que excluyen días (feriados), varios horarios para el mismo trabajo, clústeres. | Si Hangfire alcanza. |
| Worker Service aparte (`dotnet new worker`) | Procesos pesados que no deben quitarle recursos a la API. Se instala como servicio de Windows o como contenedor. | Para algo chico, porque es otro proyecto que desplegar. |
| Programador de tareas de Windows o SQL Server Agent | Una consola o un stored procedure a una hora fija. El SQL Agent es lo normal para procesos que son 100 % base de datos. | Si la lógica vive en la API y necesita sus servicios. |

### Correr a una hora fija sin Hangfire
Con Hangfire basta el cron. Con un `BackgroundService`, se calcula cuánto falta para la próxima hora y se espera eso (va dentro del `try` del `ExecuteAsync`):

```csharp
// Todos los días a las 00:05 de Santo Domingo.
var zona = TimeZoneInfo.FindSystemTimeZoneById("America/Santo_Domingo");
while (!stoppingToken.IsCancellationRequested)
{
    var ahora = TimeZoneInfo.ConvertTime(reloj.GetUtcNow(), zona).DateTime;
    var proxima = ahora.Date.AddMinutes(5);      // hoy a las 00:05
    if (proxima <= ahora)
        proxima = proxima.AddDays(1);            // ya pasó: mañana

    await Task.Delay(proxima - ahora, reloj, stoppingToken);
    await EjecutarUnaVezAsync(stoppingToken);
}
```

### Zona horaria
- `GetLocalNow()` usa la zona del servidor. En Azure y en contenedores el servidor suele estar en UTC, y a las 8:00 p. m. de Santo Domingo ya es "mañana" en UTC. En producción conviene convertir de forma explícita: `TimeZoneInfo.ConvertTime(reloj.GetUtcNow(), zonaDelBanco)`.
- En Hangfire, sin `RecurringJobOptions.TimeZone` el cron se interpreta en UTC: `5 0 * * *` correría a las 8:05 p. m. de Santo Domingo.
- Santo Domingo está en UTC-4 todo el año (no tiene horario de verano). El id IANA es `America/Santo_Domingo` y el de Windows es `SA Western Standard Time`.

### Hangfire en producción
`Hangfire.InMemory` pierde los trabajos al reiniciar. En producción se usa SQL Server, y Hangfire crea sus tablas solo, en el esquema `HangFire`:

```csharp
// dotnet add package Hangfire.SqlServer --version 1.8.25
builder.Services.AddHangfire(c => c
    .SetDataCompatibilityLevel(CompatibilityLevel.Version_180)
    .UseSimpleAssemblyNameTypeSerializer()
    .UseRecommendedSerializerSettings()
    .UseSqlServerStorage(builder.Configuration.GetConnectionString("Hangfire")));
```

El dashboard debe protegerse con `new DashboardOptions { Authorization = new[] { new MiFiltro() } }`, donde `MiFiltro` implementa `IDashboardAuthorizationFilter` (por ejemplo, revisa que el usuario tenga el rol Admin). A los trabajos se les pasan ids, no entidades: los argumentos se guardan como JSON en la base.

## Copiar y pegar en 6 pasos
1. `dotnet new webapi -n Procesos.Api -f net8.0 --use-controllers`.
2. Paquetes: `dotnet add package Hangfire.AspNetCore --version 1.8.25`, `dotnet add package Hangfire.InMemory --version 1.0.0` (en producción `Hangfire.SqlServer`, ver arriba) y `dotnet add package Microsoft.EntityFrameworkCore.Sqlite --version 8.0.34` (o `SqlServer`).
3. Copia [Datos/](src/Procesos.Api/Datos) y cambia las entidades por las tuyas. Si tu proceso paga o cobra algo, deja una tabla como `InteresesAplicados` con su índice único: es lo que lo hace idempotente.
4. Copia [Procesos/](src/Procesos.Api/Procesos): la lógica (`CalculadoraIntereses`, `ServicioPrestamos`), el worker, el trabajo de Hangfire y la bitácora.
5. En tu `Program.cs`, copia los bloques `PASO 1` a `PASO 4` y los registros de servicios del principio. En `appsettings.json`, copia la sección `Procesos`.
6. Copia [tests/Procesos.Tests](tests/Procesos.Tests) y cambia los montos esperados por los de tus datos.

## Archivos clave
| Archivo | Para qué sirve | Qué tocar si lo reutilizo |
|---|---|---|
| [InteresesDiariosWorker.cs](src/Procesos.Api/Procesos/InteresesDiariosWorker.cs) | El `BackgroundService`: `PeriodicTimer`, un scope por ejecución, el try/catch que evita que se caiga y las opciones validadas al arrancar. | El servicio que llama. El intervalo se cambia en `appsettings.json`. |
| [CalculadoraIntereses.cs](src/Procesos.Api/Procesos/CalculadoraIntereses.cs) | La lógica de intereses: cuentas pendientes de hoy, cálculo, redondeo y un solo `SaveChanges`. | La fórmula y el filtro de cuentas. |
| [PrestamosVencidosJob.cs](src/Procesos.Api/Procesos/PrestamosVencidosJob.cs) | El trabajo de Hangfire con `[AutomaticRetry]`. Registra la ejecución y relanza el error. | Reintentos y esperas. |
| [ServicioPrestamos.cs](src/Procesos.Api/Procesos/ServicioPrestamos.cs) | Marca los vencidos con `ExecuteUpdateAsync` (un solo `UPDATE`, EF Core 7+). | La condición de vencido. |
| [RegistroEjecuciones.cs](src/Procesos.Api/Procesos/RegistroEjecuciones.cs) | Guarda cada ejecución con su propio `DbContext` y nunca lanza error. | Nada. |
| [Modelos.cs](src/Procesos.Api/Datos/Modelos.cs) y [AppDbContext.cs](src/Procesos.Api/Datos/AppDbContext.cs) | Entidades, índice único `(CuentaId, Fecha)` y datos de ejemplo. | Tus entidades. |
| [ProcesosController.cs](src/Procesos.Api/Controllers/ProcesosController.cs) | Ver cuentas, préstamos y la bitácora, y lanzar los procesos a mano. | Nada, o quitarlo. |
| [Program.cs](src/Procesos.Api/Program.cs) | Registro en `PASO 1` a `PASO 4`: worker, Hangfire, base y trabajo recurrente. | Almacenamiento de Hangfire, cron y zona horaria. |
| [appsettings.json](src/Procesos.Api/appsettings.json) | `Habilitado`, `Intervalo` y `Cron`. | Los valores de producción: el intervalo en un día, o el cron. |
| [Procesos.Api.http](src/Procesos.Api/Procesos.Api.http) | Pedidos de prueba en orden, para Visual Studio o VS Code. | Nada. |
| [tests/Procesos.Tests](tests/Procesos.Tests) | Cálculo e idempotencia con un reloj fijo, el worker que sigue vivo tras un error, el host que se apaga sin try/catch, los reintentos de Hangfire y la API completa. | Montos esperados. |

## Si da error
| Error | Causa | Solución |
|---|---|---|
| `Cannot consume scoped service 'Procesos.Api.Datos.AppDbContext' from singleton 'Microsoft.Extensions.Hosting.IHostedService'.` al arrancar | El worker pide el `DbContext` en el constructor, y un `BackgroundService` es singleton. | Inyectar `IServiceScopeFactory` y crear un scope en cada ejecución. |
| La API se apaga sola y el log dice `BackgroundService failed` y luego `The HostOptions.BackgroundServiceExceptionBehavior is configured to StopHost.` | Una excepción salió de `ExecuteAsync`. Desde .NET 6 eso detiene toda la aplicación. | try/catch dentro del ciclo, por ejecución (ver `EjecutarUnaVezAsync`). |
| El worker deja de correr después del primer error, pero la API sigue arriba | El try/catch está fuera del ciclo: el primer error saca la ejecución del `while` y el proceso termina. | El ciclo afuera y el try/catch adentro, por ejecución. |
| `InvalidOperationException: Unable to find the required services. Please add all the required services by calling 'IServiceCollection.AddHangfire'...` | Se usa `UseHangfireDashboard` sin `AddHangfire`. | `builder.Services.AddHangfire(...)` antes de `Build()`. |
| Los trabajos se quedan en "Enqueued" y nunca corren | Falta `AddHangfireServer()`. | Agregarlo, o correr el servidor de Hangfire en otro proceso que use el mismo almacenamiento. |
| El dashboard responde 401 desde otra máquina | Por defecto solo abre desde localhost. | `DashboardOptions.Authorization` con un filtro propio (ver arriba). |
| `TimeZoneNotFoundException: The time zone ID 'America/Santo_Domingo' was not found on the local computer.` | Windows viejo sin ICU: solo conoce los ids de Windows. | Usar `"SA Western Standard Time"`, o convertir con `TimeZoneInfo.TryConvertIanaIdToWindowsId`. |
| El trabajo corre a las 8:05 p. m. y no a las 00:05 | Hangfire interpreta el cron en UTC si no se le da una zona. | `new RecurringJobOptions { TimeZone = ... }`. |
| `OptionsValidationException: DataAnnotation validation failed for 'InteresesOptions' members: 'Intervalo' with the error: 'The field Intervalo must be between 00:00:01 and 1.00:00:00.'.` | `Intervalo` en 0 o mayor a un día en `appsettings.json`. | Corregir el valor (`"00:00:30"`, `"1.00:00:00"`). |
| `'IQueryable<Prestamo>' does not contain a definition for 'ExecuteUpdateAsync'` | EF Core 6 o anterior: `ExecuteUpdate` existe desde EF Core 7. | Subir a EF Core 8, o cargar las entidades, cambiarlas y `SaveChanges`. |
| `SQLite does not support expressions of type 'DateTimeOffset' in ORDER BY clauses.` (o `'decimal'`) | Limitación de SQLite. En SQL Server no pasa. | Ordenar por `Id` o en memoria, después de `ToListAsync`. |
| Intereses pagados dos veces el mismo día | El proceso no revisa si ya corrió, o dos servidores lo corren a la vez. | Anotar lo aplicado por cuenta y día con un índice único, como `InteresesAplicados`. |

## Cómo lo explico al evaluador
- Separé el "qué" del "cuándo". La lógica está en servicios que reciben `TimeProvider`, y el worker o Hangfire solo deciden cuándo llamarla. Así la pruebo con un reloj fijo, sin esperar a que pase el tiempo.
- Un `BackgroundService` es singleton, así que creo un scope por ejecución para tener un `DbContext` nuevo. Además atrapo el error de cada ejecución, porque desde .NET 6 una excepción sin atrapar apaga toda la API.
- Los procesos son idempotentes. Si corren dos veces o se caen a la mitad, no pagan dos veces: cada interés queda anotado por cuenta y día con un índice único, lo que también protege si dos servidores corren a la vez.
- Para horarios fijos, reintentos y un historial visible uso Hangfire con almacenamiento en SQL Server. El trabajo relanza el error para que Hangfire lo reintente, y cada ejecución queda en una bitácora.

## Comandos
```bash
cd 20-procesos-programados
dotnet run --project src/Procesos.Api    # abre http://localhost:5200/hangfire (Swagger en /swagger)
dotnet test                              # 16 tests

curl http://localhost:5200/api/cuentas                            # saldos con el interés de hoy
curl http://localhost:5200/api/procesos/ejecuciones               # bitácora: una entrada cada 30 segundos
curl -X POST http://localhost:5200/api/procesos/intereses         # {"cuentas":0}: ya se aplicó hoy
curl -X POST http://localhost:5200/api/procesos/prestamos-vencidos  # 202 con el id del trabajo
curl http://localhost:5200/api/prestamos                          # P-0001 y P-0004 ya salen "Vencido"
```
