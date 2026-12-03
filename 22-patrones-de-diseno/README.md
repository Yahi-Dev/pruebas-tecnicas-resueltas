# 22 - Patrones de diseño

## Enunciado
> Un ejemplo realista de cada patrón en el dominio bancario: Strategy (comisiones por tipo de cuenta), Factory, Builder (estado de cuenta), Decorator (logging o caché sobre un repositorio), Adapter (buró de crédito legado), Observer (alerta por transacción grande), Repository + Unit of Work, Specification y Singleton con AddSingleton. README con una tabla: patrón, problema que resuelve, cuándo usarlo y cuándo NO.

Es una consola con DI registrada igual que en una API, con cinco cuentas de ejemplo y 46 tests. `dotnet run --project src/Patrones` corre una demo de los nueve patrones.

| Cuenta | Titular | Tipo | Saldo | Para qué está |
|---|---|---|---|---|
| 1000000001 | Ana Martínez | Ahorro | 3,500.00 | Bajo el mínimo de 5,000: paga 150 de comisión |
| 1000000002 | Luis Rodríguez | Corriente | 32,000.00 | Bajo 50,000: paga 350 de comisión |
| 1000000003 | Carmen Peña | Ahorro | 900,000.00 | Hace la transferencia grande (650,000) |
| 1000000004 | José Fernández | Nómina | 1,200.00 | Activa, pero sin movimientos desde 2025 |
| 1000000005 | Rosa Castillo | Ahorro | 2,000.00 | Inactiva: no paga comisión ni recibe transferencias |

### Los nueve patrones
| Patrón | Problema que resuelve | Cuándo usarlo | Cuándo NO | Dónde está |
|---|---|---|---|---|
| **Strategy** | Una regla que cambia según el tipo (la comisión de ahorro, corriente o nómina) termina en un `if`/`switch` grande, copiado en varios lugares. | Varias formas de hacer lo mismo que se eligen en tiempo de ejecución: comisiones, tarifas, cálculo de intereses, reglas por canal. | Dos casos que no van a crecer: un `if` se lee mejor. | [Strategy/Comisiones.cs](src/Patrones/Strategy/Comisiones.cs) |
| **Factory** | Cada lugar que crea el objeto tiene que conocer todas las clases concretas y repetir la decisión de cuál usar. | Cuando la clase concreta depende de un dato (tipo de cuenta, proveedor, canal) y se pide desde varios lugares. | Si hay una sola clase, o si basta con inyectar la interfaz con DI. | [Factory/ComisionFactory.cs](src/Patrones/Factory/ComisionFactory.cs) |
| **Builder** | Un objeto con muchas partes, varias opcionales, que hay que validar y calcular al final. Un constructor de 10 parámetros nadie lo lee. | Estados de cuenta, reportes, mensajes armados por partes, datos de prueba. | Objetos de 2 o 3 propiedades: un `record` o un inicializador alcanza. | [Builder/EstadoDeCuentaBuilder.cs](src/Patrones/Builder/EstadoDeCuentaBuilder.cs) |
| **Decorator** | Agregar log, caché o reintentos a una clase sin tocarla y sin que quien la usa se entere. | Cosas transversales sobre una interfaz: medir tiempos, cachear algo caro (el buró cobra cada consulta), reintentar. | Si lo nuevo es regla de negocio (va en la clase), o si ya hay un mecanismo para eso: middleware, behaviors de MediatR (proyecto 21), Polly (proyecto 15). | [Decorator/](src/Patrones/Decorator/) |
| **Adapter** | Un sistema viejo o externo con una interfaz incómoda (texto separado por `\|`, cédula sin guiones, síncrono) que no se puede cambiar. | Integraciones: buró de crédito, core bancario viejo, SOAP, proveedores de SMS. El formato raro queda en una sola clase. | Si el servicio externo ya habla como tu sistema (un SDK moderno): envolverlo es una capa de más. | [Adapter/BuroCreditoAdapter.cs](src/Patrones/Adapter/BuroCreditoAdapter.cs) |
| **Observer** | Después de una transferencia hay que hacer varias cosas (alerta a cumplimiento, aviso al cliente, auditoría) y el servicio terminaría conociéndolas todas. | Reacciones a un hecho que pueden crecer y que no deben tumbar la operación si fallan. | Si el paso es parte obligatoria de la operación (debitar, guardar): eso va en el servicio, no en un observador cuyo fallo se ignora. | [Observer/Observadores.cs](src/Patrones/Observer/Observadores.cs) |
| **Repository + Unit of Work** | Consultas de EF Core regadas por controllers y servicios, y varias escrituras que tienen que quedar todas o ninguna. | Métodos con nombres del negocio, probar la lógica sin la base, guardar los cambios de varios repositorios en una sola transacción. | Un CRUD simple con EF Core: el `DbContext` ya es una unidad de trabajo y el `DbSet` ya es un repositorio. Un `IRepository<T>` genérico encima solo repite. | [Repositorio/Repositorios.cs](src/Patrones/Repositorio/Repositorios.cs) |
| **Specification** | Las mismas reglas de filtro ("activa", "saldo bajo el mínimo") copiadas en varias consultas, y otra vez en memoria. | Reglas que se combinan (`And`, `Or`, `Not`) y se reutilizan en consultas, reportes y validaciones. | Un filtro que se usa en un solo lugar: un `Where` directo se lee mejor. | [Specification/Specifications.cs](src/Patrones/Specification/Specifications.cs) |
| **Singleton** | Algo que tiene que ser uno solo y compartido (la tasa del día, una caché). Con una instancia por petición se pierde lo que se cargó. | Servicios sin estado, o con estado compartido a propósito y seguro entre hilos: tasa de cambio, configuración, cachés. | Nada que dependa de la petición (el usuario actual, el `DbContext`): eso es Scoped. Y nunca como variable `static` global. | [Singleton/TasaDeCambio.cs](src/Patrones/Singleton/TasaDeCambio.cs) |

### Cómo se juntan en una transferencia
```text
TransferenciaService.TransferirAsync("1000000003", "1000000002", 650,000)
  unidad.Cuentas.ObtenerPorNumeroAsync   CuentaRepositoryConLog (Decorator) -> CuentaRepository (Repository, EF Core)
  reglas                                 activas, saldo suficiente
  cambios en memoria                     origen -650,000, destino +650,000, unidad.Transacciones.Agregar(...)
  unidad.GuardarCambiosAsync()           Unit of Work: un solo SaveChanges, los dos saldos y la transacción o nada
  observadores (Observer), ya guardado:
    AlertaTransaccionGrande              TasaDeCambio (Singleton): 650,000 / 60.00 = 10,833.33 USD >= 10,000 -> avisa a cumplimiento
    AvisoAlCliente                       "Transferiste 650,000.00 a la cuenta terminada en 0002. Saldo disponible: 250,000.00."
```
La comisión del mes junta los otros: `ComisionService` pide las cuentas con `CuentaActivaSpec` (Specification), le pide a `ComisionFactory` (Factory) la regla de cada tipo (Strategy) y guarda todo con un solo `GuardarCambiosAsync` (Unit of Work).

### Ciclo de vida en DI
| Ciclo | Una instancia por | Aquí | Regla |
|---|---|---|---|
| `AddSingleton` | Toda la aplicación | `TasaDeCambio`, `ComisionFactory`, `ServicioBuroLegado`, `IMemoryCache`, `TimeProvider` | Tiene que ser seguro entre hilos y nunca recibir algo Scoped. |
| `AddScoped` | Petición (scope) | `AppDbContext`, repositorios, `UnitOfWork`, adapter, observadores, servicios | Lo normal para todo lo que toca la base. |
| `AddTransient` | Cada vez que se pide | No se usa aquí | Objetos livianos sin estado. |

Un servicio puede recibir otros que vivan igual o más que él: un Scoped puede recibir un Singleton, pero un Singleton no puede recibir un Scoped (dependencia cautiva: se quedaría con el `DbContext` de la primera petición para siempre).

### Singleton clásico y AddSingleton
```csharp
// Clásico: constructor privado + instancia estática. Funciona, pero es estado global: no se puede cambiar en un test.
public sealed class TasaDeCambioClasica
{
    private static readonly Lazy<TasaDeCambioClasica> _instancia = new(() => new TasaDeCambioClasica());
    public static TasaDeCambioClasica Instancia => _instancia.Value;   // Lazy ya es seguro entre hilos
    private TasaDeCambioClasica() { }
}

// En .NET: una clase normal, y el contenedor garantiza que hay una sola.
builder.Services.AddSingleton<TasaDeCambio>();
```

### La Factory cuando las estrategias necesitan dependencias
Aquí la Factory crea las estrategias con `new` porque no necesitan nada. Si una necesitara un repositorio o la configuración, que las cree el contenedor y la Factory las elija por tipo:
```csharp
public interface IComisionStrategy
{
    TipoCuenta Tipo { get; }                       // cada estrategia dice de qué tipo es
    decimal CalcularComisionMensual(Cuenta cuenta);
}

builder.Services.AddScoped<IComisionStrategy, ComisionAhorro>();     // una línea por estrategia
builder.Services.AddScoped<IComisionStrategy, ComisionCorriente>();
builder.Services.AddScoped<IComisionStrategy, ComisionNomina>();
builder.Services.AddScoped<ComisionFactory>();                         // Scoped, porque recibe Scoped

public class ComisionFactory(IEnumerable<IComisionStrategy> estrategias)
{
    private readonly Dictionary<TipoCuenta, IComisionStrategy> _porTipo = estrategias.ToDictionary(e => e.Tipo);

    public IComisionStrategy Crear(TipoCuenta tipo) => _porTipo.TryGetValue(tipo, out var estrategia)
        ? estrategia
        : throw new NotSupportedException($"No hay regla de comisión para las cuentas de tipo {tipo}.");
}
```

### Preguntas que suelen hacer
| Pregunta | Respuesta corta |
|---|---|
| ¿Strategy y Factory no son lo mismo? | No. Strategy es la familia de clases intercambiables (cómo se calcula). Factory es quien decide cuál de ellas usar. Aquí van juntas. |
| ¿Por qué Decorator y no heredar de `CuentaRepository`? | Con herencia el log queda pegado a una implementación. El decorator envuelve cualquier `ICuentaRepository` y se pueden apilar varios (log, caché, reintentos). |
| ¿Observer o un `event` de C#? | Con `event`, alguien tiene que suscribir y desuscribir a mano, y un publicador que vive mucho deja vivos a sus suscriptores. Con DI cada observador es una línea de registro con su ciclo de vida. MediatR hace lo mismo con `INotification`. |
| ¿Repository encima de EF Core? | El `DbContext` ya es Unit of Work y el `DbSet` ya es Repository. Lo agrego si quiero métodos con nombres del negocio, esconder EF de la capa de aplicación o probar sin base. En un CRUD simple uso el `DbContext` directo. |
| ¿Adapter o Facade? | Adapter cambia una interfaz por la que el cliente espera (lo mismo, en otro formato). Facade pone una interfaz simple delante de un subsistema complicado (varias llamadas detrás de una). |
| ¿El Singleton es un antipatrón? | El clásico con `static` tiene mala fama: es estado global, esconde dependencias y no se cambia en un test. Con `AddSingleton` se inyecta como cualquier dependencia y en los tests se reemplaza. |

## Copiar y pegar en 5 pasos
1. Busca en la tabla de abajo qué carpeta copiar según lo que pidan. Pégala en tu proyecto, en la capa que dice su bloque `PARA USAR ESTE ARCHIVO` (Application/ o Infrastructure/), y cambia el namespace `Patrones.X` por el tuyo.
2. Si el patrón usa la base, copia `Dominio/Modelos.cs` o cambia `Cuenta` y `Transaccion` por tus entidades, y agrega los `DbSet` en tu `AppDbContext`.
3. Copia a `Program.cs` las líneas de ese patrón que están en [Registro.cs](src/Patrones/Registro.cs), con el mismo ciclo de vida, después de `AddDbContext`.
4. Inyecta en tu servicio o controller la interfaz (`ICuentaRepository`, `IUnitOfWork`, `IBuroCredito`) o el servicio (`TransferenciaService`, `ComisionService`).
5. Copia los tests de ese patrón (y `Comun.cs` si usan la base) y corre `dotnet test`.

| Si piden... | Copia | Registra |
|---|---|---|
| Comisiones o tarifas que cambian por tipo | `Strategy/` + `Factory/` | `AddSingleton<ComisionFactory>()` |
| Un estado de cuenta o reporte armado por partes | `Builder/` | Nada: se usa con `new` |
| Log o caché sin tocar la clase | `Decorator/` | El registro a mano de `Registro.cs` (PASO 2 o PASO 3) |
| Integrar un sistema viejo | `Adapter/` | `AddSingleton<ServicioBuroLegado>()` + `AddScoped<BuroCreditoAdapter>()` |
| Alertas o avisos después de una operación | `Observer/` + `Servicios/TransferenciaService.cs` | Un `AddScoped<ITransferenciaObserver, X>()` por observador |
| Repository + Unit of Work | `Repositorio/` | `AddScoped` de los tres |
| Filtros que se combinan | `Specification/` | Nada: son clases normales |
| Singleton | `Singleton/` | `AddSingleton<TasaDeCambio>()` |

## Archivos clave
| Archivo | Para qué sirve | Qué tocar si lo reutilizo |
|---|---|---|
| [Registro.cs](src/Patrones/Registro.cs) | Todo el registro de DI, con el ciclo de vida de cada cosa y los decorators. | Copiar a `Program.cs` las líneas del patrón que uses. |
| [Strategy/Comisiones.cs](src/Patrones/Strategy/Comisiones.cs) | Una clase por regla de comisión. | Montos y reglas (`CAMBIA AQUÍ`). |
| [Factory/ComisionFactory.cs](src/Patrones/Factory/ComisionFactory.cs) | El único `switch` que elige la estrategia. | Una línea por tipo nuevo. |
| [Builder/EstadoDeCuentaBuilder.cs](src/Patrones/Builder/EstadoDeCuentaBuilder.cs) | Arma el estado de cuenta paso a paso; `Construir()` valida, ordena y calcula. | Las partes (`Con...`) y lo obligatorio. |
| [Decorator/CuentaRepositoryConLog.cs](src/Patrones/Decorator/CuentaRepositoryConLog.cs) | Log de tiempos encima del repositorio. | Desde cuántos ms es lenta. |
| [Decorator/BuroCreditoConCache.cs](src/Patrones/Decorator/BuroCreditoConCache.cs) | Caché encima del buró. | Cuánto dura un reporte guardado. |
| [Adapter/BuroCreditoAdapter.cs](src/Patrones/Adapter/BuroCreditoAdapter.cs) | Traduce la cédula y la respuesta del buró viejo. | La lectura de los campos. |
| [Adapter/ServicioBuroLegado.cs](src/Patrones/Adapter/ServicioBuroLegado.cs) | Simula el buró viejo. | Nada: en la vida real es la librería de ellos. |
| [Observer/Observadores.cs](src/Patrones/Observer/Observadores.cs) | La interfaz, la alerta de transacción grande y el aviso al cliente. | Umbral, destinatarios, observadores nuevos. |
| [Repositorio/Repositorios.cs](src/Patrones/Repositorio/Repositorios.cs) | Repositorios y `UnitOfWork`. | Métodos con nombres de tu negocio. |
| [Specification/Specifications.cs](src/Patrones/Specification/Specifications.cs) | La base con `And`/`Or`/`Not` y las reglas. | Reglas nuevas (tres líneas cada una). |
| [Singleton/TasaDeCambio.cs](src/Patrones/Singleton/TasaDeCambio.cs) | La tasa del día, compartida y segura entre hilos. | De dónde se carga. |
| [Servicios/TransferenciaService.cs](src/Patrones/Servicios/TransferenciaService.cs) | Transferencia con Unit of Work y Observer. | Las reglas de la transferencia. |
| [Servicios/ComisionService.cs](src/Patrones/Servicios/ComisionService.cs) | Comisión del mes con Specification, Factory + Strategy y Unit of Work. | Que no cobre dos veces el mismo mes (ver el `OJO`). |
| [Program.cs](src/Patrones/Program.cs) | La demo de consola. | Nada. |
| [tests/Patrones.Tests/](tests/Patrones.Tests/) | 46 tests, un archivo por patrón. `Comun.cs` arma SQLite y DI igual que la demo. | Copiar el del patrón que uses. |

## Si da error
| Error | Causa | Solución |
|---|---|---|
| `A circular dependency was detected for the service of type 'Patrones.Repositorio.ICuentaRepository'.` | El decorator se registró con `AddScoped<ICuentaRepository, CuentaRepositoryConLog>()` y él mismo pide un `ICuentaRepository`. | Registro a mano: la clase concreta por su nombre y la interfaz con una lambda que la envuelve (`Registro.cs`, PASO 2). |
| `Cannot consume scoped service 'Patrones.Datos.AppDbContext' from singleton '...'.` | Un Singleton recibe algo Scoped en el constructor (dependencia cautiva). | Hazlo Scoped, o inyecta `IServiceScopeFactory` y crea un scope cada vez que necesites el `DbContext`. |
| `Cannot resolve scoped service 'Patrones.Datos.AppDbContext' from root provider.` | Se pidió algo Scoped fuera de un scope (en `Program.cs` o en un `BackgroundService`). | `using var scope = app.Services.CreateScope();` y pídelo a `scope.ServiceProvider`. |
| `Unable to resolve service for type 'Patrones.Datos.AppDbContext' while attempting to activate 'Patrones.Repositorio.UnitOfWork'.` | Falta `AddDbContext`, o una línea de `Registro.cs`. | Registra el `DbContext` antes de `AgregarPatrones()`. |
| `The LINQ expression 'c' could not be translated.` | Specification combinada con un parámetro en la lambda y otro en el cuerpo: no se cambió el parámetro, o se leyó `Criterio` dos veces. | `CambiarParametro` y leer `Criterio` una sola vez, como en `Specifications.cs`. |
| `variable 'c' of type 'Patrones.Dominio.Cuenta' referenced from scope '', but it is not defined` | Lo mismo, al compilar la regla en memoria (`EsSatisfechaPor`). | Lo mismo. |
| Sin error, pero la consulta trae la tabla completa | `Criterio` declarado como `Func<T, bool>` en vez de `Expression<Func<T, bool>>`: EF Core no lo puede traducir y filtra en memoria. | Usa `Expression<Func<T, bool>>`. |
| `SQLite does not support expressions of type 'decimal' in ORDER BY clauses.` | `OrderBy(c => c.Saldo)` con SQLite (en SQL Server sí funciona). | Ordena por otra columna, o trae la lista y ordena en memoria. |
| `Non-overridable members (here: ServicioBuroLegado.ConsultarHistorial) may not be used in setup / verification expressions.` | Moq solo simula métodos `virtual` o de interfaces. | Marca el método `virtual` o, mejor, simula la interfaz (`IBuroCredito`). |
| `Non-exhaustive switch expression failed to match its input. Unmatched value was 99.` | Al `switch` de la Factory le falta la rama `_ =>` y llegó un valor que no está. | Deja siempre `_ => throw new NotSupportedException(...)` con un mensaje del negocio. |
| `SQLite Error 19: 'UNIQUE constraint failed: Transacciones.Referencia'.` dentro de un `DbUpdateException` | Dos transacciones con la misma referencia. La unidad de trabajo no guardó nada (tampoco los saldos). | Es lo esperado: todo o nada. Genera la referencia con `Guid` o con una `SEQUENCE`. |

## Cómo lo explico al evaluador
- Cada patrón resuelve un problema del banco: Strategy + Factory para que una comisión nueva sea una clase nueva y no otro `if`, y Builder para el estado de cuenta, que tiene partes opcionales y cálculos al final.
- El Adapter deja el formato raro del buró viejo en una sola clase, y el Decorator de caché va encima sin tocarlo, porque cada consulta al buró se paga.
- La transferencia guarda los dos saldos y la transacción con un solo `SaveChanges` (Unit of Work), y avisa a los observadores después de guardar; si un aviso falla, la transferencia queda hecha.
- No meto un patrón si no hay un problema: con EF Core un CRUD simple no necesita un repositorio genérico, y el Singleton es `AddSingleton`, no una variable estática.

## Comandos
```bash
dotnet restore
dotnet build
dotnet run --project src/Patrones                           # demo de los nueve patrones
dotnet test                                                 # 46 tests
dotnet test --filter "FullyQualifiedName~ObserverTests"     # solo los de un patrón
```
