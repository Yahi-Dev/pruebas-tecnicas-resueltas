# 15 - Consumir una API externa (HttpClientFactory, Polly y caché)

API de tasas de cambio que consume una API REST pública con un cliente tipado de `IHttpClientFactory`, deserializa el JSON con System.Text.Json, aplica timeout por intento, reintentos exponenciales con jitter y circuit breaker (Polly v8 con `Microsoft.Extensions.Http.Resilience`), guarda el resultado en `IMemoryCache` y responde cada falla con ProblemDetails. Trae una API falsa para trabajar sin internet.

## Enunciado

> El banco necesita convertir montos entre monedas usando una API pública de tasas de cambio (por ejemplo `https://open.er-api.com/v6/latest/USD`). Construye un servicio que la consuma:
> - `GET api/tasas/{moneda}` devuelve las tasas de una moneda base y `GET api/conversiones?monto=100&de=USD&a=DOP` convierte un monto.
> - Usa `IHttpClientFactory` con un cliente tipado. La URL base, el timeout y los minutos de caché salen de configuración y se validan al arrancar.
> - Agrega reintentos con espera exponencial, timeout por intento y circuit breaker.
> - Guarda el resultado en caché para no llamar a la API externa en cada petición.
> - Maneja errores de red, timeouts, JSON inválido y monedas inexistentes con respuestas claras y log.
> - Tiene que poder ejecutarse y probarse sin internet.

## Copiar y pegar en 8 pasos

1. Copia las carpetas `src/TasasCambio.Api/ApiExterna/` y `src/TasasCambio.Api/Tasas/` a tu API y cambia el namespace `TasasCambio.Api` por el tuyo.
2. Agrega el paquete: `dotnet add package Microsoft.Extensions.Http.Resilience --version 8.10.0`.
3. Pega la sección `"TasasApi"` de [appsettings.json](src/TasasCambio.Api/appsettings.json) en tu `appsettings.json`.
4. Copia [Errores/ApiExternaExceptionHandler.cs](src/TasasCambio.Api/Errores/ApiExternaExceptionHandler.cs) y en `Program.cs` agrega: `builder.Services.AddTasasDeCambio(builder.Configuration);`, `builder.Services.AddProblemDetails();`, `builder.Services.AddExceptionHandler<ApiExternaExceptionHandler>();` y, después del `Build()`, `app.UseExceptionHandler();`.
5. Copia [Controllers/TasasController.cs](src/TasasCambio.Api/Controllers/TasasController.cs) o inyecta `ITasaCambioService` en tu propio controller.
6. Si la API externa es otra: copia una respuesta real y ajusta el record de [RespuestaTasasExterna.cs](src/TasasCambio.Api/ApiExterna/RespuestaTasasExterna.cs) (`[JsonPropertyName]` por campo) y la ruta y el mapeo en [TasaCambioClient.cs](src/TasasCambio.Api/ApiExterna/TasaCambioClient.cs) (donde dice `CAMBIA AQUÍ`).
7. Para trabajar sin internet copia también `src/ApiTasasFalsa` (agrégalo a la solución con `dotnet sln add`), deja `"UsarApiFalsa": true` y levanta las dos APIs.
8. Tests: copia `tests/TasasCambio.Tests/Comun/` (handler falso y armado de DI) y los tests que necesites; corre `dotnet test`.

## Archivos clave

| Archivo | Para qué sirve | Qué tocar si lo reutilizo |
|---|---|---|
| [src/TasasCambio.Api/ApiExterna/RegistroTasasCambio.cs](src/TasasCambio.Api/ApiExterna/RegistroTasasCambio.cs) | Registra en una línea: Options validadas, cliente tipado (BaseAddress y timeout), Polly, caché y servicio | Valores del circuit breaker; cambiar a `AddStandardResilienceHandler()` |
| [src/TasasCambio.Api/ApiExterna/TasaCambioClient.cs](src/TasasCambio.Api/ApiExterna/TasaCambioClient.cs) | Llama, deserializa, pasa a `TasasDto` y convierte cada falla en `ApiExternaException` con log | Ruta del endpoint externo y mapeo |
| [src/TasasCambio.Api/ApiExterna/RespuestaTasasExterna.cs](src/TasasCambio.Api/ApiExterna/RespuestaTasasExterna.cs) | Record que calca el JSON externo con `[JsonPropertyName]` | Campos de tu API externa |
| [src/TasasCambio.Api/ApiExterna/TasasApiOptions.cs](src/TasasCambio.Api/ApiExterna/TasasApiOptions.cs) | Opciones con DataAnnotations (`ValidateOnStart`) y el switch `UsarApiFalsa` | Rangos y nombres |
| [src/TasasCambio.Api/ApiExterna/ApiExternaException.cs](src/TasasCambio.Api/ApiExterna/ApiExternaException.cs) | Error propio con el código HTTP para nuestro cliente (502, 503, 504) | Nada |
| [src/TasasCambio.Api/Tasas/TasaCambioService.cs](src/TasasCambio.Api/Tasas/TasaCambioService.cs) | Caché con `IMemoryCache` (expira en `CacheMinutos`) y conversión con redondeo | Clave de caché y regla de negocio |
| [src/TasasCambio.Api/Tasas/TasasDtos.cs](src/TasasCambio.Api/Tasas/TasasDtos.cs) | DTOs propios de salida (no el formato externo) | Campos |
| [src/TasasCambio.Api/Controllers/TasasController.cs](src/TasasCambio.Api/Controllers/TasasController.cs) | Los dos endpoints, validación de entrada (400) y 404 | Rutas y validaciones |
| [src/TasasCambio.Api/Errores/ApiExternaExceptionHandler.cs](src/TasasCambio.Api/Errores/ApiExternaExceptionHandler.cs) | `ApiExternaException` → ProblemDetails 502 / 503 (con `Retry-After`) / 504 | Títulos |
| [src/TasasCambio.Api/Program.cs](src/TasasCambio.Api/Program.cs) | Arranque: registro, Swagger y manejo de errores | Nada |
| [src/TasasCambio.Api/appsettings.json](src/TasasCambio.Api/appsettings.json) | Sección `TasasApi`: switch falsa/real, URLs, timeouts, reintentos y caché | URLs y tiempos |
| [src/ApiTasasFalsa/Program.cs](src/ApiTasasFalsa/Program.cs) | API falsa con el mismo JSON que la real; simula demora, 500 y JSON roto | Monedas y tasas de ejemplo |
| [src/ApiTasasFalsa/appsettings.json](src/ApiTasasFalsa/appsettings.json) | Simulación por defecto; se recarga sin reiniciar | `DemoraMs`, `PorcentajeFallos`, `JsonInvalido` |
| [tests/TasasCambio.Tests/Comun/HandlerFalso.cs](tests/TasasCambio.Tests/Comun/HandlerFalso.cs) | `HttpMessageHandler` falso: respuestas en cola, demoras y contador de llamadas | Nada |
| [tests/TasasCambio.Tests/Comun/ServiciosDePrueba.cs](tests/TasasCambio.Tests/Comun/ServiciosDePrueba.cs) | DI con el registro real (`AddTasasDeCambio`) y el handler falso | Sección de configuración |
| [tests/TasasCambio.Tests/TasaCambioClientTests.cs](tests/TasasCambio.Tests/TasaCambioClientTests.cs) | Parseo, reintento tras 2 fallos, timeout, JSON inválido, moneda inexistente | JSON de ejemplo |
| [tests/TasasCambio.Tests/TasaCambioServiceTests.cs](tests/TasasCambio.Tests/TasaCambioServiceTests.cs) | Caché (el handler se llama una vez), errores sin caché y redondeo | Montos |
| [tests/TasasCambio.Tests/TasasApiTests.cs](tests/TasasCambio.Tests/TasasApiTests.cs) | Integración con `WebApplicationFactory`: 200, 400, 404, 502 y 503 | Rutas |
| [src/TasasCambio.Api/TasasCambio.Api.http](src/TasasCambio.Api/TasasCambio.Api.http) | Requests listos, incluidos los de simulación de fallos | Puertos |

### Qué pasa ante cada falla

| Situación | Qué hace Polly | Qué atrapa `TasaCambioClient` | Respuesta de la API |
|---|---|---|---|
| API apagada, DNS, conexión rechazada | reintenta 3 veces | `HttpRequestException` | 502 |
| 5xx, 408 o 429 | reintenta 3 veces; si sigue, entrega la última respuesta | código no exitoso | 502 |
| Un intento pasa de 3 s | corta ese intento y reintenta | `TimeoutRejectedException` | 504 |
| Toda la llamada pasa de 15 s (`TimeoutSegundos`) | HttpClient cancela todo | `TaskCanceledException` | 504 |
| 50 % de fallos en 30 s (mínimo 5 llamadas) | abre el circuito 15 s: falla al instante sin llamar | `BrokenCircuitException` | 503 + `Retry-After: 15` |
| 200 con JSON roto | nada (no es transitorio) | `JsonException` | 502 |
| `{"result":"error","error-type":"unsupported-code"}` (llega con 200) | nada | devuelve `null` | 404 |
| Monto menor que 0.01 o moneda que no tiene 3 letras | ni se llama | `[ApiController]` | 400 |

Pipeline del cliente, de afuera hacia adentro:

```
HttpClient.Timeout (TimeoutSegundos = 15 s, toda la llamada)
 └─ Reintento (3, exponencial 0.5 s, 1 s, 2 s + jitter)
     └─ Circuit breaker (50 % de fallos, mínimo 5 llamadas en 30 s → abierto 15 s)
         └─ Timeout por intento (TimeoutPorIntentoSegundos = 3 s)
             └─ handler primario (red real; HandlerFalso en los tests)
```

La versión de una línea es `.AddStandardResilienceHandler()` en lugar de `.AddResilienceHandler(...)`: limitador de concurrencia, timeout total de 30 s, 3 reintentos exponenciales con jitter, circuit breaker y 10 s por intento. Usa uno u otro, no los dos.

### API falsa (`src/ApiTasasFalsa`, puerto 5151)

| Parámetro (query o sección `Simulacion` de su appsettings.json) | Efecto |
|---|---|
| `demoraMs=5000` | espera 5 s antes de responder (provoca el timeout por intento) |
| `porcentajeFallos=100` | responde 500 ese porcentaje de veces (reintentos y circuit breaker) |
| `jsonInvalido=true` | responde un JSON cortado a la mitad |

Monedas de ejemplo: USD, DOP, EUR, GBP, CAD, MXN, COP y JPY; cualquier otra devuelve `unsupported-code`, igual que la real. Como `TasasCambio.Api` no manda la query, para simular fallos desde la API principal cambia `Simulacion` con la falsa corriendo (se recarga sola).

## Si da error

| Error | Causa | Solución |
|---|---|---|
| `Microsoft.Extensions.Options.OptionsValidationException: DataAnnotation validation failed for 'TasasApiOptions' members: 'BaseUrl' with the error: 'The BaseUrl field is required.'.` | Falta la sección `TasasApi` o un valor (lo revisa `ValidateOnStart` al arrancar) | Copia la sección completa; las URL empiezan con `http://` o `https://` |
| `DataAnnotation validation failed for 'TasasApiOptions' members: 'Reintentos' with the error: 'The field Reintentos must be between 1 and 10.'.` | Polly no acepta 0 reintentos | Pon 1 o más; para no reintentar, quita el `AddRetry` |
| `Unable to resolve service for type 'TasasCambio.Api.ApiExterna.ITasaCambioClient' while attempting to activate 'TasasCambio.Api.Tasas.TasaCambioService'.` | No se registró el cliente tipado | Agrega `builder.Services.AddTasasDeCambio(builder.Configuration);` en `Program.cs` |
| `An invalid request URI was provided. Either the request URI must be an absolute URI or BaseAddress must be set.` | HttpClient sin `BaseAddress` (`new HttpClient()` o cliente registrado sin la configuración) | Usa el cliente tipado del factory y revisa `http.BaseAddress` en `RegistroTasasCambio.cs` |
| 504 apenas arrancas y en el log `Polly.Timeout.TimeoutRejectedException: The operation didn't complete within the allowed timeout of '00:00:03'.` | La API falsa no está corriendo. En Windows rechazar una conexión a `localhost` tarda unos 2 s por dirección (::1 y 127.0.0.1) y supera el timeout por intento | `dotnet run --project src/ApiTasasFalsa` en otra terminal, o `"UsarApiFalsa": false` |
| `System.Net.Http.HttpRequestException: No connection could be made because the target machine actively refused it. (localhost:5151)` | Lo mismo, cuando el timeout por intento es más alto: no hay nada escuchando en ese puerto | Levanta la API falsa o revisa la URL y el puerto |
| `'<' is an invalid start of value. Path: $ \| LineNumber: 0 \| BytePositionInLine: 0.` (la API responde 502 "devolvió un JSON inválido") | La API externa devolvió HTML: página de error, proxy o URL equivocada | Prueba la URL completa con `curl` y revisa `BaseUrl` y la ruta |
| 502 "La API de tasas devolvió una respuesta incompleta." | `base_code` o `rates` llegaron `null`: faltan o están mal los `[JsonPropertyName]` (System.Text.Json compara el nombre exacto) | Copia los nombres tal cual vienen en el JSON real |
| `Polly.CircuitBreaker.BrokenCircuitException: The circuit is now open and is not allowing calls.` (503) | La API externa falló seguido y el circuito quedó abierto 15 s | Espera el `Retry-After`; en la falsa vuelve `PorcentajeFallos` a 0 |
| `The request was canceled due to the configured HttpClient.Timeout of 15 seconds elapsing.` (504) | Intentos más esperas superaron `TimeoutSegundos` | Sube `TimeoutSegundos` o baja `Reintentos` / `TimeoutPorIntentoSegundos` |

## Cómo lo explico al evaluador

- Usé `IHttpClientFactory` con un cliente tipado para no crear `HttpClient` a mano (evita agotar sockets y respeta cambios de DNS) y para tener la URL base, el timeout y la resiliencia configurados en un solo lugar, validados al arrancar.
- La resiliencia va en el pipeline del `HttpClient` con Polly v8: reintentos exponenciales con jitter para fallas transitorias, timeout por intento y circuit breaker para dejar de llamar a una API caída. El cliente solo ve el resultado final.
- El cliente traduce el JSON externo a mi propio DTO y convierte cada falla en un error con su código (502, 503, 504 o 404) y su log; los errores no se guardan en caché, así la siguiente petición vuelve a intentar.
- Para probar sin internet hice una API falsa que simula demora y fallos, y en los tests reemplacé solo el handler primario: Polly y la caché se prueban de verdad.

## Comandos

```bash
dotnet restore
dotnet build
dotnet test                                     # 18 tests

# Terminal 1: API falsa (sin internet)
dotnet run --project src/ApiTasasFalsa          # http://localhost:5151/v6/latest/USD
# Terminal 2: la API
dotnet run --project src/TasasCambio.Api        # http://localhost:5150/swagger

curl http://localhost:5150/api/tasas/USD
curl "http://localhost:5150/api/conversiones?monto=100&de=USD&a=DOP"
curl "http://localhost:5151/v6/latest/USD?porcentajeFallos=100"

# En otro proyecto
dotnet add package Microsoft.Extensions.Http.Resilience --version 8.10.0
```
