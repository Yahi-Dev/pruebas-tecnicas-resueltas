# 03 - Microservicios: diagnosticar y arreglar

## Enunciado
> Hay dos servicios: **Cuentas** (depósitos) y **Notificaciones** (SMS por HTTP y correo por una cola). Cuentas llama a Notificaciones por HTTP y además publica cada movimiento en la cola.
> En producción reportan:
> - Depósitos que a veces tardan muchísimo.
> - Clientes que reciben error 500 al depositar, pero el dinero sí entra (y al reintentar depositan dos veces).
> - Correos repetidos del mismo depósito.
> - SMS que no llegan y nadie sabe por qué: no hay nada en los logs.
> - No hay forma de seguir un depósito de un servicio al otro.
>
> Encuentra las causas, corrígelas y explica cómo diagnosticaste cada una.

`antes/` son los dos servicios con los problemas (sin pistas en el código). `despues/` es la versión corregida, con los mismos nombres para compararlas. Copia siempre de `despues/`.
La cola funciona de dos formas: **Memoria** (por defecto, no instala nada: Notificaciones hace de broker con un `Channel`) o **RabbitMq** (`docker compose up -d`).

## Copiar y pegar en 7 pasos
1. **Correlation ID**: copia [despues/Compartido/Correlacion.cs](despues/Compartido/Correlacion.cs) a tu proyecto. En `Program.cs`: `builder.Services.AddCorrelacion();` y `app.UseCorrelacion();` como **primer** middleware.
2. **Logs con el id**: en `appsettings.json` copia el bloque `"Logging"` de [despues/Cuentas.Api/appsettings.json](despues/Cuentas.Api/appsettings.json) (`IncludeScopes: true`). Cada línea mostrará `=> CorrelationId:...`.
3. **Resiliencia HTTP**: `dotnet add package Microsoft.Extensions.Http.Resilience --version 8.10.0`. Copia [despues/Cuentas.Api/Notificaciones/ClienteNotificaciones.cs](despues/Cuentas.Api/Notificaciones/ClienteNotificaciones.cs), cambia el nombre del cliente y la ruta, y registra con `builder.Services.AgregarClienteNotificaciones(builder.Configuration);`. Copia también la sección `"Servicios"` del appsettings.
   - Si no hay tiempo: `builder.Services.AddHttpClient<MiCliente>(...).AddStandardResilienceHandler();` trae timeout, reintentos y circuit breaker con valores por defecto.
4. **No tumbar la operación principal**: en el controlador, lo que va después de guardar (avisos, eventos) va con `try/catch` + `LogError`, y la respuesta dice qué falló (ver `Depositar` en [despues/Cuentas.Api/Controllers/CuentasController.cs](despues/Cuentas.Api/Controllers/CuentasController.cs)).
5. **Consumidor idempotente**: copia `MensajesProcesados` y el `if (!_procesados.IntentarRegistrar(...))` de [despues/Notificaciones.Api/Mensajeria/Procesamiento.cs](despues/Notificaciones.Api/Mensajeria/Procesamiento.cs). El mensaje debe traer un `MensajeId` (Guid) que se crea al publicarlo.
6. **RabbitMQ bien configurado** (si piden cola): copia `ConsumidorRabbitMq` de [despues/Notificaciones.Api/Mensajeria/Consumidores.cs](despues/Notificaciones.Api/Mensajeria/Consumidores.cs) y `PublicadorRabbitMq` de [despues/Cuentas.Api/Mensajeria/Publicadores.cs](despues/Cuentas.Api/Mensajeria/Publicadores.cs): `autoAck: false` + `BasicAck`, `durable: true`, `Persistent = true`, una sola conexión.
7. **Health checks**: `builder.Services.AddHealthChecks();` y `app.MapHealthChecks("/health");`. Después `dotnet build` y `dotnet test` en `despues/`.

## Archivos clave
| Archivo | Para qué sirve | Qué tocar si lo reutilizo |
|---|---|---|
| [despues/Compartido/Correlacion.cs](despues/Compartido/Correlacion.cs) | Middleware que lee o crea `X-Correlation-Id`, lo devuelve y abre el scope de log; handler que lo pasa a las llamadas HTTP salientes. | Nada. Solo registrarlo. |
| [despues/Compartido/Contratos.cs](despues/Compartido/Contratos.cs) | Mensajes entre servicios (con `MensajeId` y `CorrelationId`) y `ColaOptions`. | Campos de tus mensajes. |
| [despues/Cuentas.Api/Notificaciones/ClienteNotificaciones.cs](despues/Cuentas.Api/Notificaciones/ClienteNotificaciones.cs) | Cliente tipado con timeout total, reintentos, circuit breaker y timeout por intento; nunca lanza, devuelve `false` y deja log. | Nombre de la clase, ruta del endpoint, sección de configuración. |
| [despues/Cuentas.Api/Controllers/CuentasController.cs](despues/Cuentas.Api/Controllers/CuentasController.cs) | Depósito que no se pierde si fallan los avisos; responde `smsEnviado` y `correoEncolado`. | Tu operación principal y tus avisos. |
| [despues/Cuentas.Api/Mensajeria/Publicadores.cs](despues/Cuentas.Api/Mensajeria/Publicadores.cs) | Publicador en memoria (HTTP + `AddStandardResilienceHandler`) y RabbitMQ (conexión única, cola durable, mensaje persistente con `MessageId`). | Nombre de la cola. |
| [despues/Notificaciones.Api/Mensajeria/Procesamiento.cs](despues/Notificaciones.Api/Mensajeria/Procesamiento.cs) | `ProcesadorMovimientos` idempotente, `MensajesProcesados`, cola en memoria (`Channel`). | Lo que hace tu procesador. |
| [despues/Notificaciones.Api/Mensajeria/Consumidores.cs](despues/Notificaciones.Api/Mensajeria/Consumidores.cs) | `BackgroundService` en memoria y de RabbitMQ (ack manual, reintento de conexión al arrancar). | Nombre de la cola, prefetch. |
| [despues/Cuentas.Api/appsettings.json](despues/Cuentas.Api/appsettings.json) | URL de Notificaciones, tiempos de resiliencia, tipo de cola y logs con scopes. | URL, tiempos, `Cola:Tipo`. |
| [despues/Tests/](despues/Tests/) | 16 tests: reintentos, 400 sin reintento, circuito abierto, timeout, propagación del Correlation ID, depósito con Notificaciones caído, duplicado ignorado, health. | Nombres de tus clases. |
| [docker-compose.yml](docker-compose.yml) | RabbitMQ con panel web y healthcheck. | Nada. |
| [pruebas.http](pruebas.http) | Peticiones para reproducir cada caso. | Puertos si los cambias. |

## Cómo diagnosticar cada caso
Orden que sigo: **reproducir → mirar los logs de los dos servicios → buscar en el código el patrón sospechoso → arreglar → test que lo demuestre**.

| # | Problema | Síntoma | Cómo lo diagnostico | Arreglo aplicado |
|---|---|---|---|---|
| 1 | `catch { }` vacío alrededor de la llamada HTTP a Notificaciones. | El SMS no llega y no hay ni una línea en el log. | Reproduzco con `--Simulacion:PorcentajeFallos=100`: el depósito responde 200 y la consola está vacía. Ctrl+F `catch` y busco bloques vacíos. | `ClienteNotificaciones` registra el error con la cuenta y el CorrelationId, y la respuesta trae `smsEnviado: false`. |
| 2 | `HttpClient` sin timeout (el default es 100 s). | Depósitos lentos cuando Notificaciones está lento: con 4 s de latencia el depósito tardó 4,3 s; si se cuelga, 100 s. | `curl -w "%{time_total}"` o el tiempo de Swagger, comparado con la latencia del servicio llamado (`--Simulacion:LatenciaMs=4000`). | Timeout por intento (2 s) y timeout total (10 s) en el pipeline de Polly. |
| 3 | El fallo de un aviso tumba el depósito que ya se guardó. | Con Notificaciones apagado: **500 al cliente (después de 8 s), pero el saldo sí subió**. El cliente reintenta y deposita dos veces. | Apago Notificaciones, hago el POST (500) y luego `GET /api/cuentas/1001`: el saldo aumentó. El stack trace apunta a `PublicadorHttpEnMemoria.PublicarAsync`. | Lo que va después de guardar no lanza: `try/catch` con log y banderas en la respuesta. En producción: patrón **Outbox** (el evento se guarda en la misma transacción y otro proceso lo publica) + clave de idempotencia en el POST. |
| 4 | Sin reintentos. | Con fallos intermitentes (503) se pierden SMS al azar. | `--Simulacion:PorcentajeFallos=30` y varios depósitos: algunos SMS no aparecen en `/api/notificaciones/enviadas`. | Retry exponencial con jitter, **solo** para errores transitorios (5xx, 408, 429, timeout, red). Un 400 no se reintenta. |
| 5 | Sin circuit breaker. | Con Notificaciones caído, cada depósito espera todos los reintentos y el problema se contagia a Cuentas. | En el log, muchos `OnRetry` seguidos y la latencia alta de forma sostenida. | Circuit breaker: con 50 % de fallos en 30 s (mínimo 5 llamadas) corta 15 s y falla al instante (`BrokenCircuitException`, se registra como warning). |
| 6 | URL de Notificaciones quemada en el código (`http://localhost:5031`). | Funciona en local y en Docker/QA falla con `Connection refused (localhost:5031)`. | Ctrl+F `new Uri("http` y `localhost`. | `Servicios:Notificaciones:UrlBase` en appsettings, que se pisa con la variable de entorno `Servicios__Notificaciones__UrlBase`. |
| 7 | Sin Correlation ID. | Imposible saber qué línea del log de Notificaciones corresponde a un depósito. | Intento seguir un depósito concreto en los dos logs: no hay nada en común. | Middleware `X-Correlation-Id` + handler en el `HttpClient` + scope en los logs + `CorrelationId` dentro del mensaje de la cola. Busco `CorrelationId:demo-001` en las dos consolas. |
| 8 | Consumidor no idempotente. | Correos repetidos del mismo depósito. | `--Simulacion:DuplicarMensajes=true` en Cuentas: aparecen dos "Correo a 1001" con el mismo saldo. Las colas entregan **al menos una vez**: el duplicado va a pasar. | `MensajesProcesados.IntentarRegistrar(MensajeId)` antes de procesar; en el log queda "Mensaje repetido, se ignora". En producción: tabla con `MensajeId` como PK en la misma transacción (Inbox). |
| 9 | RabbitMQ con `autoAck: true`. | Si el procesamiento falla, el mensaje se pierde para siempre. | Provoco una excepción en el procesador y miro el panel (http://localhost:15672 → Queues): la cola queda en 0. | `autoAck: false`; `BasicAck` solo si terminó bien; `BasicNack` con requeue una vez (después iría a una dead-letter queue). |
| 10 | Cola no durable y mensajes no persistentes. | Al reiniciar RabbitMQ se pierden los mensajes pendientes. | Con mensajes en cola: `docker compose restart rabbitmq` y la cola desaparece. | `durable: true` en los dos `QueueDeclare` y `Persistent = true` al publicar. |
| 11 | Una conexión a RabbitMQ por cada mensaje publicado. | Publicar es lento y con carga se agotan las conexiones. | Panel → Connections: se abre y cierra una por cada depósito. | Una sola conexión para toda la app y `lock` sobre el canal (no es thread-safe). |
| 12 | Notificaciones no arranca si RabbitMQ todavía no está listo. | `BrokerUnreachableException` al iniciar y el proceso termina (pasa mucho con docker compose). | Arranco Notificaciones con `--Cola:Tipo=RabbitMq` antes que RabbitMQ. | Reintento de conexión cada 5 s en el `BackgroundService` + `await Task.Yield()` para no frenar el arranque; `healthcheck` en el compose. |
| 13 | `catch { }` vacío en el consumidor en memoria. | Mensajes que fallan desaparecen sin rastro. | Ctrl+F `catch` en los `BackgroundService`. | `LogError` con `MensajeId` y `CorrelationId`, y sigue con el próximo mensaje. |
| 14 | Sin health checks. | Docker/Kubernetes no sabe si el servicio está vivo; el balanceador le sigue mandando tráfico. | `GET /health` responde 404. | `AddHealthChecks()` + `MapHealthChecks("/health")`. |

Extra que ayuda al diagnosticar: .NET ya propaga el `TraceId` entre servicios (encabezado `traceparent`); en los logs de `despues/` se ve el mismo `TraceId` en los dos servicios. El `CorrelationId` propio es más fácil de leer, lo puede mandar el cliente y viaja también dentro de los mensajes de la cola.

## Si da error
| Error | Causa | Solución |
|---|---|---|
| `Unable to resolve service for type 'Microsoft.AspNetCore.Http.IHttpContextAccessor'` | El `CorrelationIdHandler` necesita el accessor y no está registrado. | `builder.Services.AddCorrelacion();` (registra el accessor y el handler). |
| `No service for type 'Compartido.CorrelationIdHandler' has been registered` | `.AddHttpMessageHandler<CorrelationIdHandler>()` sin registrar el handler. | `AddCorrelacion()` o `builder.Services.AddTransient<CorrelationIdHandler>();` |
| `The 'InnerHandler' property must be null` | El `DelegatingHandler` se registró como Singleton o se reutiliza la misma instancia. | Registrarlo como **Transient**. |
| `BrokenCircuitException: The circuit is now open` | El circuito está abierto porque Notificaciones viene fallando. Es lo esperado. | Revisar Notificaciones (`/health`); el circuito se prueba solo después de `CircuitoPausa`. |
| `TimeoutRejectedException` en el log | Un intento tardó más que `TimeoutPorIntento`. | Ver por qué está lento el otro servicio o subir el timeout en appsettings. |
| `ValidationException` de Polly al primer uso del cliente (`MinimumThroughput`, `MaxRetryAttempts`...) | Valores fuera de rango en la configuración. | `Reintentos` ≥ 1, `CircuitoMinimoLlamadas` ≥ 2, `CircuitoVentana` y `CircuitoPausa` ≥ 0,5 s, timeouts ≥ 10 ms. |
| `BrokerUnreachableException: None of the specified endpoints were reachable` | RabbitMQ no está corriendo o el host es otro. | `docker compose up -d` y revisar `Cola:Host` (en docker es `rabbitmq`, no `localhost`). |
| `PRECONDITION_FAILED - inequivalent arg 'durable' for queue 'movimientos'` | La cola ya existe con otra configuración (por ejemplo la creó `antes/`, que no es durable). | Borrar la cola en el panel (Queues → movimientos → Delete) o `docker compose down -v`. |
| `ACCESS_REFUSED - Login was refused` | Usuario o clave incorrectos. `guest` solo entra desde la misma máquina en un RabbitMQ instalado a mano. | Revisar `Cola:Usuario`/`Cola:Clave`; con el contenedor de `docker-compose.yml` sirve `guest`/`guest`. |
| El consumidor de RabbitMQ no recibe nada y no hay error | `AsyncEventingBasicConsumer` sin `DispatchConsumersAsync = true`. | Agregarlo en la `ConnectionFactory`. |
| `Cannot consume scoped service 'ProcesadorMovimientos' from singleton` | Un `BackgroundService` es Singleton y pide un servicio Scoped por constructor. | Inyectar `IServiceScopeFactory` y crear un scope por mensaje. |
| `Failed to bind to address http://127.0.0.1:5030: address already in use` | Ya hay otra instancia corriendo (por ejemplo `antes/` y `despues/` a la vez). | Cerrarla o cambiar el puerto en `Properties/launchSettings.json`. |

## Cómo lo explico al evaluador
- Primero reproduje cada reporte con los parámetros de simulación (latencia, porcentaje de fallos, mensajes duplicados) y miré los logs de los dos servicios; el caso más grave era que un aviso fallido devolvía 500 cuando el depósito ya estaba guardado.
- Agregué un Correlation ID que viaja por HTTP y dentro de los mensajes, y logs con scope, para poder seguir un depósito de punta a punta.
- La llamada HTTP quedó con timeout, reintentos solo para errores transitorios y circuit breaker (Polly v8), y los avisos ya no tumban la operación principal: se registran y la respuesta dice qué falló.
- En la cola asumí entrega "al menos una vez": consumidor idempotente por `MensajeId`, ack manual, cola durable y mensajes persistentes; en producción completaría con Outbox e Inbox en la base de datos.

## Comandos
```bash
# Versión corregida, cola en memoria (no instala nada)
cd 03-microservicios-debug/despues
dotnet build                                         # 0 errores, 0 warnings
dotnet test                                          # 16 tests en verde
dotnet run --project Notificaciones.Api              # terminal 1 -> http://localhost:5031/swagger
dotnet run --project Cuentas.Api                     # terminal 2 -> http://localhost:5030/swagger

# Reproducir los casos (también sirven en antes/)
dotnet run --project Notificaciones.Api -- --Simulacion:LatenciaMs=4000       # lentitud
dotnet run --project Notificaciones.Api -- --Simulacion:PorcentajeFallos=60   # fallos intermitentes
dotnet run --project Cuentas.Api -- --Simulacion:DuplicarMensajes=true        # mensajes duplicados
curl -w "  [%{http_code} en %{time_total}s]\n" -X POST http://localhost:5030/api/cuentas/1001/depositos \
  -H "Content-Type: application/json" -H "X-Correlation-Id: demo-001" -d "{\"monto\":100}"

# Con RabbitMQ (desde 03-microservicios-debug/)
docker compose up -d                                 # panel: http://localhost:15672 (guest / guest)
dotnet run --project despues/Notificaciones.Api -- --Cola:Tipo=RabbitMq
dotnet run --project despues/Cuentas.Api -- --Cola:Tipo=RabbitMq
docker compose down -v                               # apaga y borra las colas

# Versión con problemas
cd 03-microservicios-debug/antes
dotnet build
dotnet run --project Notificaciones.Api
dotnet run --project Cuentas.Api
```
