# 24 - DDD: dominio rico

## Enunciado
> Modelar la cuenta bancaria con la lógica adentro: Depositar, Retirar y Transferir, un value object `Dinero` inmutable, excepciones de dominio, invariantes y domain events.
> - Las reglas viven en la entidad: desde afuera no se puede dejar una cuenta inválida.
> - El dinero siempre lleva su moneda, y mezclar monedas es un error.
> - Cada regla rota es una excepción con nombre, que la API devuelve como 422 con un código.
> - Los cambios importantes generan domain events, que se publican después de guardar.

API en el puerto 5240 con dos proyectos: `Banca.Domain`, sin paquetes, y `Banca.Api`, con EF Core y SQLite. Tiene 40 tests. Es el mismo negocio que los proyectos 21 y 23, pero aquí el foco está en el modelo.

### Modelo anémico contra dominio rico
```csharp
// Anémico: la entidad es una bolsa de datos y la regla vive en un servicio. Cualquiera se la puede saltar.
public class Cuenta { public decimal Saldo { get; set; } }
if (cuenta.Saldo < monto) throw new Exception("Saldo insuficiente");
cuenta.Saldo -= monto;              // y nada impide que otro servicio haga cuenta.Saldo = -500

// Rico: la entidad cuida sus reglas. Desde afuera solo se le puede pedir algo.
cuenta.Retirar(Dinero.De(monto, Moneda.DOP), ahora);   // valida, descuenta, deja el movimiento y el evento
```

### Las piezas
| Pieza | Aquí | Qué la define |
|---|---|---|
| Entidad | `Cuenta`, `Movimiento` | Tiene identidad (el número, el Id): dos cuentas con el mismo saldo siguen siendo dos cuentas. |
| Value object | [Dinero](src/Banca.Domain/Comun/Dinero.cs) | Lo definen sus valores: es inmutable, se compara por valor y se valida al crearse. |
| Agregado y raíz | `Cuenta` con sus `Movimientos` | Se cambia entero, siempre por la raíz: los movimientos no se tocan desde afuera (`IReadOnlyCollection`, constructor `internal`). Es la frontera de consistencia. |
| Invariante | Saldo nunca negativo, misma moneda, cuenta activa, monto positivo | Lo que siempre es cierto. Cada método lo revisa antes de cambiar nada. |
| Excepción de dominio | [ExcepcionDeDominio](src/Banca.Domain/Comun/ExcepcionDeDominio.cs) y sus hijas | Una regla rota con nombre, mensaje y código. |
| Domain event | [Eventos.cs](src/Banca.Domain/Cuentas/Eventos.cs) | Algo que pasó, nombrado en pasado. Otros reaccionan sin que la cuenta los conozca. |
| Servicio de aplicación | [CuentasService](src/Banca.Api/Aplicacion/CuentasService.cs) | Carga, llama a un método de la cuenta y guarda. No tiene reglas. |

### Invariantes de Cuenta
| Regla | Dónde se revisa | Si se rompe |
|---|---|---|
| El saldo nunca queda negativo | `ExigirFondos` (Retirar y Transferir) | `SaldoInsuficienteException`: 422 con `"codigo": "saldo-insuficiente"` |
| La operación es en la moneda de la cuenta | `ExigirQuePuedaOperar`, y `Dinero` al sumar o comparar | `MonedaDistintaException`: 422, `moneda-distinta` |
| Una cuenta bloqueada no mueve dinero | `ExigirQuePuedaOperar` | `CuentaBloqueadaException`: 422, `cuenta-bloqueada` |
| Monto positivo, con 2 decimales como máximo | `ExigirQuePuedaOperar` y `Dinero.De` | `ExcepcionDeDominio`: 422, `regla-de-negocio` |
| No se transfiere a la misma cuenta | `Transferir` | `ExcepcionDeDominio`: 422, `regla-de-negocio` |
| Cada cambio de saldo deja su movimiento | `Acreditar` y `Debitar` (privados) | No se puede romper: no hay otra forma de cambiar el saldo. |

### Transferir: dos cuentas, una transacción
```csharp
// PASO 1: las reglas de LAS DOS cuentas antes de cambiar nada. Si una falla, ninguna queda a medias.
ExigirQuePuedaOperar(monto);
destino.ExigirQuePuedaOperar(monto);
ExigirFondos(monto);
// PASO 2: mover el dinero.   PASO 3: un solo evento, TransferenciaRealizada.
```
El servicio carga las dos cuentas, llama a `origen.Transferir(destino, ...)` y hace un solo `SaveChangesAsync`, así las dos cuentas y sus movimientos se guardan juntos o no se guarda nada. El test `Transferir_DestinoBloqueado_NoLeQuitaNadaAlOrigen` prueba el PASO 1.

En DDD estricto, una transacción cambia un solo agregado. Con las dos cuentas en la misma base, un método que recibe la otra cuenta es lo práctico. Si la lógica no le pertenece a ninguna de las dos (comisiones, límites entre cuentas), va en un servicio de dominio. Si las cuentas vivieran en servicios distintos, sería un proceso con eventos y compensación (saga).

### Domain events: cuándo salen
```text
cuenta.Retirar(...)               Cuenta anota DineroRetirado en su lista (todavía no sale)
db.SaveChangesAsync()             BancaDbContext junta los eventos de las cuentas que va a guardar
   base.SaveChangesAsync()        guarda; si falla, lanza y los eventos no salen
   LimpiarEventos()               para no publicarlos dos veces
   despachador.PublicarAsync()    AvisoDeRetiro: "Aviso a la cuenta 1000000002: retiro de DOP 1,500.00 ..."
                                  AlertaTransferenciaGrande: "Transferencia grande de ... por DOP 550,000.00"
```

| | Publicar antes de guardar (misma transacción) | Publicar después de guardar (aquí) |
|---|---|---|
| Sirve para | Cambiar otros agregados que tienen que guardarse junto con este. | Avisos y efectos hacia afuera: correo, SMS, colas, alertas. |
| Riesgo | Si el guardado falla, el correo ya salió. | Si el proceso se cae entre guardar y publicar, el evento se pierde. |
| Cómo se cubre | No mandar nada externo desde ahí. | Patrón Outbox: el evento se guarda en una tabla en la misma transacción y un `BackgroundService` (proyecto 20) lo publica después. |

Un manejador que falla no deshace la operación ni frena a los demás: el despachador registra el error y sigue.

### Cómo se guarda `Dinero` con EF Core 8
`ComplexProperty` lo guarda como columnas de la tabla del dueño: `Saldo_Monto` y `Saldo_Moneda` en `Cuentas`; `Monto_Monto`, `Monto_Moneda`, `SaldoDespues_Monto` y `SaldoDespues_Moneda` en `Movimientos`.

| | `ComplexProperty` (EF Core 8) | `OwnsOne` |
|---|---|---|
| Qué es para EF Core | Un valor sin identidad. | Una entidad escondida, con la llave del dueño. |
| La misma instancia en dos lugares | Sin problema. | Falla. Aquí el saldo de la cuenta es el mismo objeto que el `SaldoDespues` de su movimiento, y al guardar sale `InvalidCastException: Unable to cast object of type 'System.Int64' to type 'System.Int32'.` |
| Puede ser null | No (en EF Core 8). | Sí. |
| Para un value object | Lo indicado desde EF Core 8. | Lo que había antes. |

`Movimiento` no tiene `CuentaId`: para el dominio, un movimiento es parte de su cuenta. La llave foránea es una shadow property, que existe en la tabla y para EF Core pero no en la clase.

### Preguntas típicas
- **¿Entidad o value object?** Si importa CUÁL es (una cuenta, un cliente), es una entidad. Si solo importa CUÁNTO o QUÉ VALE (dinero, una dirección, un rango de fechas), es un value object.
- **¿Por qué `Dinero` y no un `decimal`?** Con un `decimal` suelto (obsesión por los primitivos), nada impide sumar pesos con dólares, y la regla de los decimales se repite en cada lugar. `Dinero` la pone en un solo sitio.
- **¿Por qué excepciones y no `Result`?** Una regla rota corta la operación, y la excepción no se puede ignorar por descuido. `Result` también sirve (el proyecto 01 lo usa); lo importante es ser consistente.
- **¿Un agregado puede tener a otro adentro?** No como propiedad: se referencia por identidad (el número). `Transferir` recibe la otra cuenta solo mientras dura la operación.
- **¿El dominio rico no hace entidades gigantes?** Cuando crece, se reparte: value objects con su lógica (como `Dinero`), servicios de dominio para lo que cruza agregados y estrategias para reglas que cambian (proyecto 22).

### Relación con otros proyectos
- [23-clean-architecture](../23-clean-architecture): la misma `Cuenta` con reglas, en capas, sin `Dinero` ni eventos.
- [22-patrones-de-diseno](../22-patrones-de-diseno): el Observer de las transferencias es la versión sin DDD de los domain events.
- [08-transferencia-entre-cuentas](../08-transferencia-entre-cuentas): control de concurrencia para dos operaciones simultáneas sobre la misma cuenta.
- [21-cqrs-mediatr](../21-cqrs-mediatr): con MediatR, los eventos se publican como `INotification`.

## Copiar y pegar en 6 pasos
1. El dominio, sin paquetes: `dotnet new classlib -n Banca.Domain -f net8.0`. Copia [Comun/](src/Banca.Domain/Comun) (`Dinero`, `Moneda`, `RaizDeAgregado`, `IEventoDeDominio` y `ExcepcionDeDominio`) y [Cuentas/](src/Banca.Domain/Cuentas).
2. La API, desde la misma carpeta: `dotnet new webapi -n Banca.Api -f net8.0 --use-controllers`, `dotnet add Banca.Api package Microsoft.EntityFrameworkCore.Sqlite --version 8.0.34` y `dotnet add Banca.Api reference Banca.Domain`.
3. Copia `Datos/` (el `DbContext` que publica los eventos, las configuraciones con `ComplexProperty` y los datos de ejemplo), `Eventos/`, `Aplicacion/`, `Controllers/` y `Errores/`.
4. En `Program.cs`, los `PASO 1` a `PASO 5` y `public partial class Program { }` al final. En `appsettings.json`, `ConnectionStrings:Banca` y la línea de `ExceptionHandlerMiddleware`.
5. Para una regla nueva: un método en `Cuenta` que primero valida y después cambia, más una excepción propia si necesita nombre y código. Para una reacción nueva: una clase que herede de `ManejadorDeEvento<ElEvento>` y su línea `AddScoped<IManejadorDeEvento, ...>` en `Program.cs`.
6. Los tests: empieza por [Dominio/](tests/Banca.Tests/Dominio), que no necesitan base ni mocks.

## Archivos clave
| Archivo | Para qué sirve | Qué tocar si lo reutilizo |
|---|---|---|
| [Domain/Cuentas/Cuenta.cs](src/Banca.Domain/Cuentas/Cuenta.cs) | La raíz del agregado: `Abrir`, `Depositar`, `Retirar`, `Transferir` y `Bloquear`, con las invariantes. | Tus reglas. |
| [Domain/Comun/Dinero.cs](src/Banca.Domain/Comun/Dinero.cs) | El value object: inmutable, igualdad por valor, operadores y reglas de moneda y decimales. | Nada (las monedas, en `Moneda.cs`). |
| [Domain/Comun/RaizDeAgregado.cs](src/Banca.Domain/Comun/RaizDeAgregado.cs) | La lista de domain events pendientes del agregado. | Nada. |
| [Domain/Cuentas/Eventos.cs](src/Banca.Domain/Cuentas/Eventos.cs) y [Excepciones.cs](src/Banca.Domain/Cuentas/Excepciones.cs) | Los eventos (en pasado) y las reglas con nombre y código. | Los tuyos. |
| [Domain/Cuentas/Movimiento.cs](src/Banca.Domain/Cuentas/Movimiento.cs) | La entidad dentro del agregado. Solo la crea `Cuenta`. | Campos. |
| [Api/Datos/BancaDbContext.cs](src/Banca.Api/Datos/BancaDbContext.cs) | Junta los eventos, guarda y los publica, en ese orden. | Nada. |
| [Api/Datos/Configuraciones.cs](src/Banca.Api/Datos/Configuraciones.cs) | `ComplexProperty` para `Dinero`, la shadow FK obligatoria y el campo privado de los movimientos. | Tablas y largos. |
| [Api/Eventos/DespachadorDeEventos.cs](src/Banca.Api/Eventos/DespachadorDeEventos.cs) | Entrega cada evento a sus manejadores. Si uno falla, sigue con los demás. | Nada. |
| [Api/Eventos/AlertaTransferenciaGrande.cs](src/Banca.Api/Eventos/AlertaTransferenciaGrande.cs) y [AvisoDeRetiro.cs](src/Banca.Api/Eventos/AvisoDeRetiro.cs) | Dos reacciones a eventos: alerta de cumplimiento y aviso al cliente. | Umbrales (`CAMBIA AQUÍ`) y canal. |
| [Api/Aplicacion/CuentasService.cs](src/Banca.Api/Aplicacion/CuentasService.cs) | Casos de uso de tres líneas: cargar, un método, guardar. | Tus casos de uso. |
| [Api/Errores/ManejadorErrores.cs](src/Banca.Api/Errores/ManejadorErrores.cs) | `ExcepcionDeDominio` a 422 con `codigo`, y 404 y 500. | Nada. |
| [Api/Banca.Api.http](src/Banca.Api/Banca.Api.http) | Pedidos de prueba, incluidos los que fallan. | Nada. |
| [tests/Banca.Tests](tests/Banca.Tests) | Dominio sin mocks (25), persistencia con SQLite en memoria (7) y la API completa (8). | Tus casos. |

## Si da error
| Error | Causa | Solución |
|---|---|---|
| `No suitable constructor was found for entity type 'Dinero'. ... Cannot bind 'monto', 'moneda' in 'Dinero(decimal monto, Moneda moneda)'` | Falta `ComplexProperty`: EF Core toma a `Dinero` por una entidad. | `builder.ComplexProperty(c => c.Saldo, ConfiguracionDinero.Aplicar);` |
| `No suitable constructor was found for entity type 'Cuenta.Saldo#Dinero'. ... Cannot bind 'monto', 'moneda' ...` | `ComplexProperty` sin nombrar `Monto` y `Moneda`: como no tienen setter, EF Core no los toma solo. | `ConfiguracionDinero.Aplicar`, que los nombra con `Property(...)`. |
| `InvalidCastException: Unable to cast object of type 'System.Int64' to type 'System.Int32'.` al guardar | `Dinero` mapeado con `OwnsOne`: la misma instancia es el saldo de la cuenta y el `SaldoDespues` de su movimiento. | `ComplexProperty`. |
| `Some services are not able to be constructed (... Unable to resolve service for type 'Banca.Api.Eventos.DespachadorDeEventos' while attempting to activate 'Banca.Api.Datos.BancaDbContext'.)` | Falta registrar el despachador que recibe el `DbContext`. | `builder.Services.AddScoped<DespachadorDeEventos>();` |
| Los eventos no salen, y no hay ningún error | Se guardó con `SaveChanges()` sin Async, o el manejador no está registrado. | `SaveChangesAsync`, y `AddScoped<IManejadorDeEvento, TuManejador>()`. |
| `The LINQ expression 'DbSet<Cuenta>() .Where(c => (int)c.Moneda == 1)' could not be translated. ... Translation of member 'Moneda' on entity type 'Cuenta' failed. This commonly occurs when the specified member is unmapped.` | Se filtró por `Cuenta.Moneda`, que es una propiedad calculada (`=> Saldo.Moneda`) y no una columna. | Filtrar por lo mapeado: `Where(c => c.Saldo.Moneda == Moneda.USD)`. |
| `DbUpdateException` con `SQLite Error 19: 'UNIQUE constraint failed: Cuentas.Numero'.` | Dos cuentas con el mismo número, por ejemplo dos aperturas al mismo tiempo. | En producción, el número sale de una SEQUENCE. Si pasa, atraparla y responder 409. |
| 400 con `"$.concepto": ["The JSON value could not be converted to Banca.Api.Aplicacion.OperacionRequest. Path: $.concepto ..."]` al mandar tildes con curl | En Windows, curl manda el texto de la línea de comandos en la codificación de la consola, no en UTF-8. | Usar Swagger o el `.http`, o guardar el cuerpo en un archivo UTF-8 y mandarlo con `--data-binary @cuerpo.json`. |
| 400 con `"$.moneda": ["The JSON value could not be converted to Banca.Api.Aplicacion.AbrirCuentaRequest. Path: $.moneda ..."]` | Una moneda que no existe, como `"EUR"`. La rechaza `[ApiController]` antes del dominio. | `"DOP"` o `"USD"`. Para agregar una: el enum `Moneda`. |

## Cómo lo explico al evaluador
- Puse las reglas dentro de `Cuenta`. El saldo y los movimientos tienen setters privados y solo cambian con Depositar, Retirar y Transferir, que revisan las invariantes antes de tocar nada: desde afuera no se puede dejar una cuenta inválida.
- El dinero es un value object inmutable con su moneda: sumar pesos con dólares o mandar tres decimales lanza una excepción de dominio. En EF Core 8 lo guardo con `ComplexProperty`, como columnas de la cuenta.
- Cada regla rota es una excepción con nombre y código (`saldo-insuficiente`, `cuenta-bloqueada`) que la API devuelve como 422, así el front no depende del texto del mensaje.
- Los cambios importantes registran domain events que se publican después de guardar: si el guardado falla, nadie se entera. Si el aviso tiene que llegar sí o sí, usaría el patrón Outbox.

## Comandos
```bash
cd 24-ddd-dominio-rico
dotnet run --project src/Banca.Api      # abre http://localhost:5240/swagger (crea src/Banca.Api/banca-ddd.db con 5 cuentas)
dotnet test                             # 40 tests

curl http://localhost:5240/api/cuentas/1000000001
curl -X POST http://localhost:5240/api/transferencias -H "Content-Type: application/json" -d "{\"origen\":\"1000000001\",\"destino\":\"1000000002\",\"monto\":5000,\"moneda\":\"DOP\"}"
curl -X POST http://localhost:5240/api/transferencias -H "Content-Type: application/json" -d "{\"origen\":\"1000000003\",\"destino\":\"1000000001\",\"monto\":5000,\"moneda\":\"DOP\"}"   # 422 saldo-insuficiente
curl -X POST http://localhost:5240/api/cuentas/1000000005/retiros -H "Content-Type: application/json" -d "{\"monto\":100,\"moneda\":\"DOP\"}"   # 422 cuenta-bloqueada
```
