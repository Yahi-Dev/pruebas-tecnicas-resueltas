# 25 - Testing completo: xUnit, Moq, FluentAssertions e integración

## Enunciado
> Tenemos un servicio de transferencias que depende de un reloj, de un notificador (correo o SMS) y de un servicio HTTP externo (lista de sanciones). Escribe sus pruebas:
> - Tests unitarios del servicio con xUnit, Moq y FluentAssertions; nombres `Metodo_Escenario_ResultadoEsperado` y Arrange-Act-Assert.
> - Decide qué se mockea y qué no, y explica por qué.
> - Casos con varios datos (`[Theory]`), incluidos montos con decimales.
> - Tests de integración de la API con `WebApplicationFactory`: status codes, ProblemDetails y el `Location` del 201, con la base en memoria y el servicio externo reemplazado.
> - Datos de prueba legibles (builders o métodos de ayuda, sin librerías) y cómo medir la cobertura.

La API (`http://localhost:5250/swagger`, SQLite `transferencias.db`) es el "sujeto de prueba"; lo importante está en [tests/Transferencias.Tests](tests/Transferencias.Tests): 50 tests (40 unitarios + 10 de integración).

| Regla de `POST api/transferencias` | Código | HTTP |
|---|---|---|
| Monto mayor que cero y con 2 decimales como máximo | `MONTO_INVALIDO` | 400 |
| Cuenta de origen y de destino distintas | `MISMA_CUENTA` | 400 |
| Las dos cuentas existen | `CUENTA_NO_ENCONTRADA` | 404 |
| Saldo suficiente | `SALDO_INSUFICIENTE` | 422 |
| Hasta 50,000 por cuenta y día UTC (el día sale del `TimeProvider`) | `LIMITE_DIARIO` | 422 |
| Desde 10,000 se consulta la lista de sanciones por el titular destino | `DESTINO_EN_REVISION` | 422 |
| La lista de sanciones no responde | `LISTA_SANCIONES_NO_DISPONIBLE` | 503 |
| Todo bien: mueve el dinero, guarda y avisa por correo (si el correo falla, la transferencia queda hecha) | | 201 + `Location` |

También hay `GET api/transferencias/{id}`, `POST api/cuentas` (201, 400 por campo, 409 número repetido) y `GET api/cuentas/{id}` (200, 404). Con `dotnet run` no hay nada escuchando en el puerto 5251, así que una transferencia de 10,000 o más tarda unos segundos (en Windows, unos 4) y responde 503: es justo el caso que los tests simulan con un fake.

## Copiar y pegar en 7 pasos
1. Copia `tests/Transferencias.Tests/` como `tests/MiApi.Tests/`, renombra el `.csproj` (ya trae las versiones: xunit 2.9.3, Moq 4.20.72, FluentAssertions 7.2.2, Mvc.Testing 8.0.34, coverlet 6.0.4), cambia su `ProjectReference` a tu API y corre `dotnet sln add tests/MiApi.Tests/MiApi.Tests.csproj`.
2. En el `Program.cs` de tu API agrega al final `public partial class Program { }`.
3. Pon detrás de una interfaz todo lo externo (`INotificador`, `IListaSancionesClient`) y usa `TimeProvider` en vez de `DateTime.UtcNow`: `builder.Services.AddSingleton(TimeProvider.System);` y recíbelo en el constructor del servicio.
4. En `Ayudas/` cambia `AppDbContext` y las entidades en [BaseDeDatosEnMemoria.cs](tests/Transferencias.Tests/Ayudas/BaseDeDatosEnMemoria.cs), [CuentaBuilder.cs](tests/Transferencias.Tests/Ayudas/CuentaBuilder.cs) y [DatosDePrueba.cs](tests/Transferencias.Tests/Ayudas/DatosDePrueba.cs); [RelojFalso.cs](tests/Transferencias.Tests/Ayudas/RelojFalso.cs) se copia tal cual.
5. Unitarios: copia el esqueleto de [TransferenciaServiceTests.cs](tests/Transferencias.Tests/Unitarios/TransferenciaServiceTests.cs) (campos con los mocks + `CrearServicio()`) y escribe un test por regla: caso feliz, cada error y qué se llama o no se llama.
6. Integración: en [ApiFactory.cs](tests/Transferencias.Tests/Integracion/ApiFactory.cs) cambia `AppDbContext` y los servicios que reemplazas; tus clases de tests van con `: IClassFixture<ApiFactory>, IAsyncLifetime` y llaman a `ReiniciarAsync()` en `InitializeAsync`.
7. `dotnet test` desde la carpeta de la solución (y `dotnet test --collect:"XPlat Code Coverage"` si piden cobertura).

## Archivos clave
| Archivo | Para qué sirve | Qué tocar si lo reutilizo |
|---|---|---|
| [src/Transferencias.Api/Program.cs](src/Transferencias.Api/Program.cs) | Registro de la BD, `TimeProvider`, notificador, `AddHttpClient` de la lista de sanciones, reglas, ProblemDetails y `public partial class Program`. | Tus servicios; la URL externa en `appsettings.json`. |
| [Application/TransferenciaService.cs](src/Transferencias.Api/Application/TransferenciaService.cs) | La lógica que se prueba, en 7 pasos; recibe todo por constructor. | Tus reglas. |
| [Application/INotificador.cs](src/Transferencias.Api/Application/INotificador.cs) / [IListaSancionesClient.cs](src/Transferencias.Api/Application/IListaSancionesClient.cs) | Las dos dependencias externas detrás de una interfaz (lo que se mockea). | Tus servicios externos. |
| [Infrastructure/ListaSancionesHttpClient.cs](src/Transferencias.Api/Infrastructure/ListaSancionesHttpClient.cs) | Cliente HTTP real (`GetFromJsonAsync`). | La ruta y el JSON del servicio. |
| [Configuracion/ManejadorErrores.cs](src/Transferencias.Api/Configuracion/ManejadorErrores.cs) | `ErrorNegocioException` -> ProblemDetails 400/404/422/503 con `codigo`. | Nada. |
| [Transferencias.Api.http](src/Transferencias.Api/Transferencias.Api.http) | Pedidos de prueba para `dotnet run`, incluidos los que fallan. | Nada. |
| [Ayudas/BaseDeDatosEnMemoria.cs](tests/Transferencias.Tests/Ayudas/BaseDeDatosEnMemoria.cs) | SQLite en memoria con la conexión abierta, siembra y revisa con contextos aparte. | Tu `AppDbContext`. |
| [Ayudas/RelojFalso.cs](tests/Transferencias.Tests/Ayudas/RelojFalso.cs) | `TimeProvider` falso con `Fijar` y `Avanzar`. | Nada. |
| [Ayudas/CuentaBuilder.cs](tests/Transferencias.Tests/Ayudas/CuentaBuilder.cs) / [DatosDePrueba.cs](tests/Transferencias.Tests/Ayudas/DatosDePrueba.cs) | Datos válidos por defecto; cada test cambia solo lo que le importa. | Tus entidades y DTOs. |
| [Ayudas/ListaSancionesFalsa.cs](tests/Transferencias.Tests/Ayudas/ListaSancionesFalsa.cs) / [NotificadorFalso.cs](tests/Transferencias.Tests/Ayudas/NotificadorFalso.cs) / [ManejadorHttpFalso.cs](tests/Transferencias.Tests/Ayudas/ManejadorHttpFalso.cs) | Fakes escritos a mano: para la DI de los tests de integración y para probar el cliente HTTP sin red. | Tus interfaces. |
| [Unitarios/TransferenciaServiceTests.cs](tests/Transferencias.Tests/Unitarios/TransferenciaServiceTests.cs) | 30 casos: Setup, ReturnsAsync, ThrowsAsync, Verify con Times, It.Is, Callback, Strict contra Loose, `TheoryData` con decimales y el reloj falso. | El patrón sirve para cualquier servicio. |
| [Unitarios/CuentaTests.cs](tests/Transferencias.Tests/Unitarios/CuentaTests.cs) / [ListaSancionesHttpClientTests.cs](tests/Transferencias.Tests/Unitarios/ListaSancionesHttpClientTests.cs) | La entidad sin mocks y el cliente HTTP con un handler falso. | Tus entidades y clientes. |
| [Integracion/ApiFactory.cs](tests/Transferencias.Tests/Integracion/ApiFactory.cs) | `WebApplicationFactory<Program>`: entorno `Testing`, quita el `DbContextOptions<AppDbContext>`, SQLite en memoria y fakes con `ConfigureTestServices`. | Tu `AppDbContext` y lo que reemplazas. |
| [Integracion/CuentasApiTests.cs](tests/Transferencias.Tests/Integracion/CuentasApiTests.cs) / [TransferenciasApiTests.cs](tests/Transferencias.Tests/Integracion/TransferenciasApiTests.cs) | 201 con `Location`, 400 por campo, 404/409/422/503 con ProblemDetails y `WithWebHostBuilder` para un solo test. | Tus endpoints. |

### Qué mockear y qué no
Regla corta: se mockea lo que sale del proceso o no es determinista; lo propio se prueba de verdad.

| Dependencia | ¿Se mockea? | Cómo se hace aquí |
|---|---|---|
| Servicio HTTP externo (lista de sanciones, buró, tasa de cambio) | Sí: es lento, se cae, a veces cobra y no controlas su respuesta. | Moq en unitarios (`ReturnsAsync(true)`, `ThrowsAsync(new HttpRequestException(...))`); `ListaSancionesFalsa` en integración. |
| Correo, SMS, notificaciones | Sí: un test nunca debe mandar un correo de verdad. | `Mock<INotificador>` con `Verify`/`Callback`; `NotificadorFalso` en integración. |
| Reloj (`DateTime.Now`), `Guid.NewGuid()`, `Random` | Sí: no son deterministas. | `TimeProvider` + `RelojFalso` (hora fija y `Avanzar`). |
| Colas, archivos, otros sistemas | Sí. | Una interfaz propia y su mock o fake. |
| `HttpClient` | No directamente (`GetAsync` no es virtual). | Mock de la interfaz que lo usa, o un `HttpMessageHandler` falso para probar el cliente mismo. |
| Entidades (`Cuenta`), value objects, DTOs, records | No: son datos y reglas propias. | `new` o `CuentaBuilder`. |
| `DbContext` / `DbSet` | No: mockearlo es frágil y no ejecuta el SQL. | SQLite en memoria (EF InMemory no tiene transacciones, no valida relaciones y deja pasar consultas que SQLite rechaza). |
| Lógica propia simple (cálculos, validaciones, mapeos) | No. | Se prueba directo (`CuentaTests`). |
| La clase que se está probando | Nunca. | `new TransferenciaService(...)` con los mocks. |
| `ILogger<T>`, `IOptions<T>` | No. | `NullLogger<T>.Instance` y `Options.Create(new ReglasTransferencia { ... })`. |

Mock o fake: un mock (Moq) se configura en cada test y sirve para verificar llamadas; un fake es una clase escrita a mano que funciona de verdad (un `HashSet`, una lista). El fake conviene cuando lo usan muchos tests o cuando va dentro del contenedor de DI, como en integración.

### Unitario contra integración
| | Unitario | Integración |
|---|---|---|
| Qué prueba | Una clase aislada (el servicio, la entidad, el cliente HTTP). | La API entera: routing, validación de `[ApiController]`, controller, servicio, EF Core, `ManejadorErrores` y JSON. |
| Qué se reemplaza | Las dependencias externas (Moq), la hora (`RelojFalso`) y la BD (SQLite en memoria). | Solo lo externo y lo no determinista, por DI (`ConfigureTestServices`). |
| Velocidad | Milisegundos. | La API arranca una vez por clase (`IClassFixture`); cada test es una petición HTTP en memoria. |
| Qué errores encuentra | Reglas de negocio mal hechas. | Registros de DI que faltan, rutas, status codes, formato del JSON y de ProblemDetails. |
| Cuántos | Muchos: un test por regla y por borde. | Pocos por endpoint: el caso feliz y los errores principales. |

### Moq y FluentAssertions en una mirada
```csharp
var lista = new Mock<IListaSancionesClient>();                               // Loose: sin Setup devuelve false/0/null
var estricta = new Mock<IListaSancionesClient>(MockBehavior.Strict);         // sin Setup lanza MockException
var notificador = new Mock<INotificador>();
Notificacion? enviada = null;

lista.Setup(l => l.EstaEnListaAsync("Maria Gomez", It.IsAny<CancellationToken>())).ReturnsAsync(true);
lista.Setup(l => l.EstaEnListaAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
     .ThrowsAsync(new HttpRequestException("Connection refused"));
notificador.Setup(n => n.EnviarAsync(It.IsAny<Notificacion>(), It.IsAny<CancellationToken>()))
     .Callback<Notificacion, CancellationToken>((n, _) => enviada = n)        // captura el argumento
     .Returns(Task.CompletedTask);
notificador.Verify(n => n.EnviarAsync(It.Is<Notificacion>(x => x.Para == "ana.perez@correo.com"),
     It.IsAny<CancellationToken>()), Times.Once);                            // Times.Never, Times.Exactly(2)...
notificador.VerifyNoOtherCalls();

saldo.Should().Be(700m);
resultado.Should().BeEquivalentTo(new { Monto = 300m, Concepto = "Pago" });  // solo esas propiedades
await accion.Should().ThrowAsync<ErrorNegocioException>().WithMessage("Saldo insuficiente*");
await accion.Should().NotThrowAsync();
transferencias.Should().HaveCount(2).And.OnlyContain(t => t.Monto > 0).And.BeInAscendingOrder(t => t.FechaUtc);
problema.Errors.Keys.Should().BeEquivalentTo("NumeroCuenta", "Email");     // sin importar el orden
notificaciones.Should().ContainSingle().Which.Para.Should().Be("ana.perez@correo.com");
```

### `[InlineData]` no acepta decimal: `TheoryData` + `MemberData`
Los argumentos de un atributo tienen que ser constantes de tipos que el CLR conoce (int, double, string, bool, enum, Type...) y `decimal` no es uno de ellos. `[InlineData(10.5m)]` no compila (CS0182). `[InlineData(10.5)]` sí compila porque xUnit convierte el double a decimal, pero el valor viaja como double: en una corrida real, `[InlineData(12345678901234.56)]` llegó al test como `12345678901234.6`. Para dinero:

```csharp
public static TheoryData<decimal, decimal, decimal> SaldosDespuesDeTransferir => new()
{
    { 1_000m, 1_000m, 0m },
    { 25_000.50m, 9_999.99m, 15_000.51m }
};

[Theory]
[MemberData(nameof(SaldosDespuesDeTransferir))]
public async Task TransferirAsync_VariosMontos_DejaElSaldoCorrecto(decimal saldoInicial, decimal monto, decimal saldoEsperado)
```

Con enteros, textos y bool, `[InlineData]` va bien (ver `TransferirAsync_CuentaQueNoExiste_LanzaNoEncontrado`).

### Constructor, `IClassFixture`, `IAsyncLifetime` y `WithWebHostBuilder`
- xUnit crea una instancia nueva de la clase por cada test: el constructor (y los inicializadores de campos) es la preparación de cada test y `Dispose()` la limpieza. Por eso los mocks de `TransferenciaServiceTests` nunca se comparten.
- `IClassFixture<ApiFactory>`: una sola `ApiFactory` (una API en memoria) para todos los tests de la clase; xUnit la crea antes del primer test y la desecha al final. Para compartirla entre varias clases existe `ICollectionFixture`.
- `IAsyncLifetime` (`InitializeAsync` / `DisposeAsync`): cuando la preparación necesita `await`, porque un constructor no puede ser async. En la clase de tests corre antes y después de cada test (aquí deja la BD vacía y crea las cuentas); en la fixture, para arrancar o limpiar algo asíncrono una sola vez (un contenedor de Testcontainers, una base real).
- `factory.WithWebHostBuilder(b => b.ConfigureTestServices(...))`: una copia de la API con un reemplazo más, solo para un test (`PostTransferencia_ListaDeSancionesCaida_Devuelve503`).

### Cobertura con coverlet
```bash
dotnet test --collect:"XPlat Code Coverage"
# -> tests/Transferencias.Tests/TestResults/<guid>/coverage.cobertura.xml
```
La primera línea del XML trae el resumen. En una corrida real: `<coverage line-rate="0.9125" branch-rate="0.851" ...>`, o sea 91 % de líneas y 85 % de ramas; `TransferenciaService` 100 %. `NotificadorLog` sale en 0 % porque los tests lo reemplazan: la cobertura dice qué código se ejecutó, no si está bien probado (un test sin aserciones también "cubre"). Para verlo en HTML se usa la herramienta ReportGenerator; para la prueba basta el XML. `TestResults/` ya está en el `.gitignore` de la raíz; bórrala al terminar.

## Si da error
| Error | Causa | Solución |
|---|---|---|
| `error CS0122: 'Program' is inaccessible due to its protection level` (en `ApiFactory.cs`) | Con top-level statements la clase `Program` es interna y el proyecto de tests no la ve. | Al final de Program.cs: `public partial class Program { }`. |
| `Microsoft.Data.Sqlite.SqliteException : SQLite Error 1: 'no such table: Cuentas'.` | Se pasó la cadena `"DataSource=:memory:"` a `UseSqlite` (cada conexión nueva es otra base vacía) o la conexión se cerró antes de tiempo. | Crear la `SqliteConnection`, `Open()`, pasar la conexión a `UseSqlite(conexion)` y cerrarla al final ([BaseDeDatosEnMemoria.cs](tests/Transferencias.Tests/Ayudas/BaseDeDatosEnMemoria.cs)). |
| `System.NotSupportedException : Unsupported expression: n => n.EnviarAsync(It.IsAny<Notificacion>(), It.IsAny<CancellationToken>())` `Non-overridable members (here: NotificadorLog.EnviarAsync) may not be used in setup / verification expressions.` | Se mockeó la clase concreta (`Mock<NotificadorLog>`) y su método no es `virtual`: Moq solo intercepta interfaces y miembros virtuales. | Mockear la interfaz: `new Mock<INotificador>()`. |
| `System.NotSupportedException : Unsupported expression: l => l.LogWarning(It.IsAny<Exception>(), It.IsAny<string>(), It.IsAny<object[]>())` `Extension methods (here: LoggerExtensions.LogWarning) may not be used in setup / verification expressions.` | `LogWarning` es un método de extensión, no un miembro de `ILogger`. | No verificar logs: `NullLogger<T>.Instance`. Si piden comprobar un log, un `ILogger` falso que guarde los mensajes. |
| `error CS0854: An expression tree may not contain a call or invocation that uses optional arguments` | El método tiene `CancellationToken ct = default` y en `Setup`/`Verify` no se pasó. | Pasar todos los argumentos: `EstaEnListaAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())`. |
| `Moq.MockException : IListaSancionesClient.EstaEnListaAsync("Maria Gomez", CancellationToken) invocation failed with mock behavior Strict.` `All invocations on the mock must have a corresponding setup.` | Mock `Strict` sin `Setup` para esa llamada. | Agregar el `Setup` o usar el mock Loose (por defecto). Si esa llamada no debía pasar, el error está en el código. |
| `Moq.MockException : Expected invocation on the mock once, but was 0 times: n => n.EnviarAsync(It.Is<Notificacion>(x => x.Para == "ana.perez@correo.com"), It.IsAny<CancellationToken>())` | El código no llamó al método, o lo llamó con otros argumentos y el `It.Is` no se cumplió. | Leer "Performed invocations" debajo del mensaje: ahí salen las llamadas reales con sus argumentos. |
| `Expected saldo to be 750M, but found 700M (difference of -50).` o `Expected property resultado.Monto to be 350M, but found 300M.` | Falló una aserción de FluentAssertions: "found" es lo que devolvió el código. | Ver si el error está en el código o en el valor esperado del test. |
| `error CS0182: An attribute argument must be a constant expression, typeof expression or array creation expression of an attribute parameter type` | `[InlineData(10.5m)]`: un decimal no puede ir en un atributo. | `TheoryData<decimal>` + `[MemberData(nameof(...))]`. |
| `The following constructor parameters did not have matching fixture data: ApiFactory factory` (al compilar avisa `xUnit1041`) | La clase pide `ApiFactory` en el constructor pero no implementa `IClassFixture<ApiFactory>`. | `public class MisTests(ApiFactory factory) : IClassFixture<ApiFactory>`. |

## Cómo lo explico al evaluador
- Mockeo solo lo que sale del proceso o no es determinista: el servicio HTTP de sanciones, el correo y el reloj (con `TimeProvider`). Las entidades, los DTOs y la lógica propia los pruebo de verdad, y el `DbContext` lo cambio por SQLite en memoria para que se ejecute el SQL real.
- Cada test sigue Arrange-Act-Assert y se llama `Metodo_Escenario_ResultadoEsperado`, así el nombre del que falla ya dice qué regla se rompió; los datos salen de un builder con valores válidos y cada test cambia solo lo que le importa.
- Con Moq simulo respuestas y caídas (`ReturnsAsync`, `ThrowsAsync`) y compruebo efectos con `Verify` y `Times` (que se avise una sola vez, que no se consulte la lista en montos bajos); uso `Strict` cuando una dependencia no se debe tocar.
- Los de integración levantan la API real con `WebApplicationFactory<Program>` y revisan status codes, ProblemDetails y el `Location` del 201; la API se comparte por clase con `IClassFixture` y la base se limpia antes de cada test con `IAsyncLifetime`.

## Comandos
```bash
cd 25-testing-completo
dotnet build TestingCompleto.sln
dotnet test TestingCompleto.sln                                   # 50 tests
dotnet test --filter "FullyQualifiedName~Unitarios"               # 40 unitarios
dotnet test --filter "FullyQualifiedName~Integracion"             # 10 de integración
dotnet test --filter "FullyQualifiedName~TransferenciaServiceTests.TransferirAsync_SaldoInsuficiente"
dotnet test --logger "console;verbosity=detailed"                 # el nombre y resultado de cada test
dotnet test --collect:"XPlat Code Coverage"                       # cobertura (TestResults/<guid>/coverage.cobertura.xml)

dotnet run --project src/Transferencias.Api                       # http://localhost:5250/swagger (crea transferencias.db)

# Desde cero (la plantilla xunit trae xunit 2.5.3 y coverlet 6.0.0; para las versiones de este repo copia el .csproj de tests)
dotnet new sln -n MiPrueba
dotnet new webapi -n Mi.Api -o src/Mi.Api -f net8.0 --use-controllers
dotnet new xunit -n Mi.Tests -o tests/Mi.Tests -f net8.0
dotnet sln add src/Mi.Api/Mi.Api.csproj tests/Mi.Tests/Mi.Tests.csproj
dotnet add tests/Mi.Tests reference src/Mi.Api
dotnet add tests/Mi.Tests package Moq --version 4.20.72
dotnet add tests/Mi.Tests package FluentAssertions --version 7.2.2
dotnet add tests/Mi.Tests package Microsoft.AspNetCore.Mvc.Testing --version 8.0.34
```
