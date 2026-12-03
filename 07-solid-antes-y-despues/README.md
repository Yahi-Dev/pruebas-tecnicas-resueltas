# 07 - SOLID antes y después

## Enunciado
> En la entrevista técnica te piden demostrar con código, no solo con definiciones, que entiendes SOLID. Usa un dominio bancario.
> - Para cada principio (S, O, L, I, D) escribe un ejemplo que lo viola y el mismo ejemplo corregido.
> - S: un servicio de estado de cuenta que calcula, formatea, envía por correo y guarda.
> - O: la comisión mensual por tipo de cuenta (Ahorro, Corriente, Nómina) sin `switch`.
> - L: una cuenta a plazo fijo que no admite retiros dentro de una jerarquía de cuentas.
> - I: una interfaz de servicio de cuenta con 10 métodos que ningún canal usa completa.
> - D: un servicio de transferencias que crea él mismo su repositorio SQL y su notificador SMTP.
> - Agrega pruebas unitarias (xUnit + Moq) que demuestren la ventaja de cada versión corregida y explica cada principio en pocas palabras.

## Copiar y pegar en 6 pasos
1. Abre la carpeta del principio que te pidan en `src/Solid/` (ej. `D_InversionDependencias/`) y copia solo `Despues.cs` a tu proyecto. `Antes.cs` sirve para explicar el problema, no se copia.
2. Cambia el namespace `Solid.X.Despues` por el de tu proyecto (ej. `Banco.Application.Transferencias`). Si tu proyecto tiene capas, reparte las clases como dice la línea "Dónde va" del bloque `PARA USAR ESTE ARCHIVO`.
3. Reemplaza las simulaciones (`Console.WriteLine`, `Dictionary`) por lo real: tu `AppDbContext` en los repositorios y tu cliente de correo en los notificadores. Busca `CAMBIA AQUÍ` con Ctrl+F.
4. Registra las dependencias en `Program.cs` copiando las líneas de "Registrar:" del bloque `PARA USAR ESTE ARCHIVO`. Para D basta con `builder.Services.AddTransferencias();`.
5. Copia el archivo de tests del principio (ej. `tests/Solid.Tests/D_InversionDependenciasTests.cs`) a tu proyecto de tests, cambia el `using Solid.X.Despues;` y agrega los paquetes: xunit 2.9.3, xunit.runner.visualstudio 2.8.2, Microsoft.NET.Test.Sdk 17.12.0, Moq 4.20.72 y FluentAssertions 7.2.2.
6. Corre `dotnet build` y `dotnet test` desde la carpeta de tu solución.

## Archivos clave
| Archivo | Para qué sirve | Qué tocar si lo reutilizo |
|---|---|---|
| [Program.cs](src/Solid/Program.cs) | Demo en consola: antes vs después de los 5 principios | Nada; es para verlo correr con `dotnet run --project src/Solid` |
| [S_ResponsabilidadUnica/Despues.cs](src/Solid/S_ResponsabilidadUnica/Despues.cs) | Calculador, formateador, notificador, repositorio y `EstadoCuentaService`, que solo los coordina | El correo real en `CorreoEstadoCuentaNotificador` y EF Core en `SqlEstadoCuentaRepository` |
| [O_AbiertoCerrado/Despues.cs](src/Solid/O_AbiertoCerrado/Despues.cs) | `ICalculadorComision`, una clase por tipo de cuenta y `ComisionService` sin switch | Los montos de cada tipo; para un tipo nuevo, una clase nueva y una línea `AddScoped` |
| [L_SustitucionLiskov/Despues.cs](src/Solid/L_SustitucionLiskov/Despues.cs) | Jerarquía de cuentas con `ICuentaConRetiro` solo en las que permiten retiro | Las reglas de sobregiro; cada cuenta nueva con retiro debe pasar los mismos tests |
| [I_SegregacionInterfaces/Despues.cs](src/Solid/I_SegregacionInterfaces/Despues.cs) | 4 interfaces por rol en vez de una de 10 métodos | Cambiar el `Dictionary` del constructor por tu repositorio antes de registrarlo en DI |
| [D_InversionDependencias/Despues.cs](src/Solid/D_InversionDependencias/Despues.cs) | `TransferenciaService` con interfaces por constructor y `AddTransferencias()` con los `AddScoped` | `SqlCuentaRepository` con tu `AppDbContext`; la línea de `INotificador` para cambiar SMTP por SMS |
| `src/Solid/*/Antes.cs` | La versión que viola cada principio, para comparar lado a lado | Nada; no se copia |
| [tests/Solid.Tests/](tests/Solid.Tests/) | 24 tests (xUnit + Moq + FluentAssertions), un archivo por principio | El `using Solid.X.Despues;` y los datos de ejemplo |

## S - Responsabilidad única

**Qué problema resuelve:** una clase que hace muchas cosas cambia por muchos motivos. Si `EstadoCuentaService` calcula, formatea, envía y guarda, un cambio en el formato puede romper el cálculo del saldo, y para probar el cálculo hay que tener SMTP y SQL Server.

**Señales de que se está violando:**
- Para describir la clase usas "y": calcula **y** formatea **y** envía **y** guarda.
- La clase mezcla `using` que no tienen nada que ver entre sí (SQL, SMTP, PDF, cálculos).
- Métodos largos con comentarios tipo "1) calcula, 2) formatea, 3) envía".
- Para probar una regla de negocio hay que levantar base de datos o correo.

**Cómo lo explico en 30 segundos:**
> "Responsabilidad única significa que una clase debe tener una sola razón para cambiar. En el ejemplo, el servicio de estado de cuenta calculaba el saldo, armaba el texto, enviaba el correo y guardaba en la base de datos, así que un cambio de formato tocaba la misma clase que calcula el dinero. Lo separé en calculador, formateador, notificador y repositorio, y el servicio solo coordina. Ahora pruebo el cálculo sin correo ni base de datos, y cambiar el formato no puede romper el saldo."

**Código:** [Antes.cs](src/Solid/S_ResponsabilidadUnica/Antes.cs) | [Despues.cs](src/Solid/S_ResponsabilidadUnica/Despues.cs) | [Tests](tests/Solid.Tests/S_ResponsabilidadUnicaTests.cs)

## O - Abierto/cerrado

**Qué problema resuelve:** cada caso nuevo obliga a modificar código que ya funcionaba (el `switch`), con riesgo de romper los casos existentes y la obligación de volver a probarlos todos.

**Señales de que se está violando:**
- `switch` o cadenas de `if/else` por tipo (`TipoCuenta`, `TipoPrestamo`, `Canal`) que crecen con cada requerimiento.
- El mismo `switch` repetido en varias clases.
- Un `enum` que hay que tocar cada vez que el negocio lanza un producto nuevo.

**Cómo lo explico en 30 segundos:**
> "Abierto/cerrado significa que puedo agregar comportamiento nuevo sin modificar código que ya funciona. La comisión mensual estaba en un switch por tipo de cuenta, y cada tipo nuevo obligaba a abrir ese método y volver a probarlo todo. Creé la interfaz ICalculadorComision con una clase por tipo, y el servicio elige la correcta con un diccionario que le llena el contenedor de dependencias. Para agregar la cuenta empresarial creo una clase y la registro; el servicio no se toca."

**Código:** [Antes.cs](src/Solid/O_AbiertoCerrado/Antes.cs) | [Despues.cs](src/Solid/O_AbiertoCerrado/Despues.cs) | [Tests](tests/Solid.Tests/O_AbiertoCerradoTests.cs)

## L - Sustitución de Liskov

**Qué problema resuelve:** una subclase que no cumple lo que promete la clase base hace fallar, en tiempo de ejecución, al código que confía en la base. El proceso que cobra comisión "a todas las cuentas" explota al llegar a un plazo fijo.

**Señales de que se está violando:**
- Un `override` que lanza `NotSupportedException` o `NotImplementedException`, o que no hace nada.
- Código que pregunta el tipo concreto: `if (cuenta is CuentaPlazoFijo) continue;`.
- Subclases que endurecen las reglas de la base (piden más o garantizan menos).
- Herencia elegida porque "se parece", no porque "se comporta igual".

**Cómo lo explico en 30 segundos:**
> "Liskov dice que cualquier subclase debe poder usarse donde se espera la clase base sin sorpresas. La cuenta a plazo fijo heredaba de Cuenta pero lanzaba NotSupportedException al retirar, así que el cobro de comisiones explotaba a mitad del proceso, y la tentación era llenar el código de 'si es plazo fijo, sáltala'. Moví el retiro a la interfaz ICuentaConRetiro, que solo implementan las cuentas que sí permiten retirar. Ahora ese error lo detecta el compilador, no el cliente en producción."

**Código:** [Antes.cs](src/Solid/L_SustitucionLiskov/Antes.cs) | [Despues.cs](src/Solid/L_SustitucionLiskov/Despues.cs) | [Tests](tests/Solid.Tests/L_SustitucionLiskovTests.cs)

## I - Segregación de interfaces

**Qué problema resuelve:** una interfaz grande obliga a implementar métodos que no aplican (terminan en `NotImplementedException`) y amarra a cada cliente con métodos que nunca usa.

**Señales de que se está violando:**
- Implementaciones con métodos que lanzan `NotImplementedException` o están vacíos.
- Interfaces con nombre genérico (`IServicioCuenta`, `IManager`) y muchos métodos.
- Fakes de prueba que tienen que implementar cosas que el test no usa.
- Cambiar un método obliga a recompilar o tocar clases que nunca lo llaman.

**Cómo lo explico en 30 segundos:**
> "Segregación de interfaces significa que ninguna clase debe depender de métodos que no usa. IServicioCuenta tenía diez métodos, y el cajero automático y la app de consulta los implementaban todos, la mayoría lanzando NotImplementedException. La dividí por rol: consulta, caja, pagos y administración. Cada canal implementa solo lo que hace, y la alerta de saldo bajo depende de IConsultaCuenta, que tiene dos métodos. Si alguien intenta retirar desde la app de consulta, ya ni compila."

**Código:** [Antes.cs](src/Solid/I_SegregacionInterfaces/Antes.cs) | [Despues.cs](src/Solid/I_SegregacionInterfaces/Despues.cs) | [Tests](tests/Solid.Tests/I_SegregacionInterfacesTests.cs)

## D - Inversión de dependencias

**Qué problema resuelve:** la lógica de negocio queda amarrada a detalles técnicos (SQL Server, SMTP). No se puede probar sin esa infraestructura ni cambiar un detalle sin editar el negocio.

**Señales de que se está violando:**
- `new` de repositorios, `DbContext`, `HttpClient` o clientes de correo dentro de un servicio.
- Clases estáticas o instancias globales para llegar a los datos (`BaseDatos.Instancia`).
- Tests que necesitan base de datos o red para probar una regla de negocio.
- Cambiar de proveedor (SMTP por SMS, SQL Server por otro motor) obliga a editar el servicio.

**Cómo lo explico en 30 segundos:**
> "Inversión de dependencias significa que la lógica de negocio depende de abstracciones y no de detalles como SQL Server o SMTP. TransferenciaService hacía new SqlCuentaRepository y new SmtpNotificador, así que no podía probarlo sin base de datos ni cambiar el correo por SMS sin editarlo. Ahora recibe ICuentaRepository e INotificador por constructor, y en Program.cs registro con AddScoped qué implementación usar. En los tests le paso mocks de Moq y verifico que guarda y notifica."

**OJO:** D (el principio) no es lo mismo que DI (la técnica). D dice de qué depender: de abstracciones. La inyección por constructor y el contenedor (`AddScoped`, `AddTransient`, `AddSingleton`) son la forma de cumplirlo en .NET. `AddScoped` crea una instancia por request HTTP y es el ciclo de vida normal para servicios y repositorios con `DbContext`.

**Código:** [Antes.cs](src/Solid/D_InversionDependencias/Antes.cs) | [Despues.cs](src/Solid/D_InversionDependencias/Despues.cs) | [Tests](tests/Solid.Tests/D_InversionDependenciasTests.cs)

## Resumen de los 5 principios
| Principio | Regla en una frase | Señal de alarma | Arreglo en este ejemplo |
|---|---|---|---|
| S - Responsabilidad única | Una clase, una sola razón para cambiar | La describes con "y": calcula y formatea y envía y guarda | `EstadoCuentaService` separado en calculador, formateador, notificador y repositorio |
| O - Abierto/cerrado | Abierto para extender, cerrado para modificar | `switch` por tipo que crece con cada producto nuevo | `ICalculadorComision`, una clase por tipo y un diccionario en `ComisionService` |
| L - Sustitución de Liskov | Una subclase se usa donde va la base sin sorpresas | `override` que lanza `NotSupportedException` o `if (x is Tipo)` | `ICuentaConRetiro` solo en las cuentas que permiten retiro |
| I - Segregación de interfaces | Ningún cliente depende de métodos que no usa | Métodos que lanzan `NotImplementedException` | `IConsultaCuenta`, `IOperacionesCaja`, `IPagos` e `IAdministracionCuenta` |
| D - Inversión de dependencias | Depender de abstracciones, no de detalles | `new SqlCuentaRepository()` dentro del servicio | Interfaces por constructor y `AddScoped` en `Program.cs` |

## Si da error
| Error | Causa | Solución |
|---|---|---|
| `System.InvalidOperationException: Unable to resolve service for type 'Solid.D.Despues.INotificador' while attempting to activate 'Solid.D.Despues.TransferenciaService'.` | Falta registrar una dependencia del constructor | Agrega `builder.Services.AddScoped<INotificador, SmtpNotificador>();` o llama `builder.Services.AddTransferencias();` |
| `System.InvalidOperationException: Cannot consume scoped service 'Solid.D.Despues.ICuentaRepository' from singleton 'Solid.D.Despues.TransferenciaService'.` | El servicio está como `AddSingleton` y su repositorio como `AddScoped` | Registra el servicio con `AddScoped`: un servicio no puede vivir más que sus dependencias |
| `System.ArgumentException: An item with the same key has already been added. Key: Ahorro` | Dos calculadores con el mismo `TipoCuenta` (o el mismo `AddScoped` repetido) | Deja un solo calculador por tipo y revisa los `AddScoped<ICalculadorComision, ...>()` |
| `System.NotSupportedException: No hay calculador de comisión para el tipo 'Empresarial'.` | Creaste la clase del tipo nuevo pero no la registraste | Agrega `builder.Services.AddScoped<ICalculadorComision, ComisionEmpresarial>();` |
| `error CS0535: 'ComisionEmpresarial' does not implement interface member 'ICalculadorComision.Calcular(Cuenta)'` | La clase nueva no implementa todos los miembros de la interfaz | Agrega el método `public decimal Calcular(Cuenta cuenta)` |
| `error CS0104: 'EstadoCuentaService' is an ambiguous reference between 'Solid.S.Antes.EstadoCuentaService' and 'Solid.S.Despues.EstadoCuentaService'` | Importaste `Antes` y `Despues` con `using` en el mismo archivo | Usa alias (`using AntesS = Solid.S.Antes;`, como en `Program.cs`) o importa solo uno |
| `error CS1503: Argument 1: cannot convert from 'System.Collections.Generic.List<Solid.L.Despues.Cuenta>' to 'System.Collections.Generic.IEnumerable<Solid.L.Despues.ICuentaConRetiro>'` | Intentaste cobrar comisión a una lista que puede traer un plazo fijo | Es el compilador cuidando L: usa `List<ICuentaConRetiro>` con cuentas que sí permiten retiro |
| `System.NotSupportedException: Unsupported expression: x => x.ObtenerPorNumero("001-0001")` con `Non-overridable members (here: SqlCuentaRepository.ObtenerPorNumero) may not be used in setup / verification expressions.` | Hiciste `new Mock<SqlCuentaRepository>()` (clase concreta, métodos no virtuales) | Mockea la interfaz: `new Mock<ICuentaRepository>()` |
| `Moq.MockException: Expected invocation on the mock once, but was 0 times: x => x.Enviar("ana.perez@correo.com", It.IsAny<string>())` | El servicio no llamó al notificador, o lo llamó con otro correo | Revisa el PASO 4 de `Transferir` y el correo de la cuenta en el Arrange del test |
| `System.NotImplementedException: The method or operation is not implemented.` | Se llamó un método que la interfaz gorda obligó a "implementar" (versión `Antes` de I) | Parte la interfaz por rol, como en `I_SegregacionInterfaces/Despues.cs` |

## Cómo lo explico al evaluador
- "Para cada principio dejé el código que lo viola y el mismo corregido, con el mismo dominio bancario, para que se vea qué cambia y por qué."
- "No apliqué SOLID por adorno: el calculador del estado de cuenta no tiene interfaz porque es lógica pura; solo abstraigo lo que toca infraestructura o lo que varía."
- "Los tests demuestran la ventaja: en D mockeo el repositorio y el notificador, en O agrego un tipo de cuenta nuevo sin tocar el servicio y en L todas las cuentas con retiro pasan las mismas pruebas."
- "En .NET, D se cumple con inyección por constructor: registro con `AddScoped` y cambiar SMTP por SMS es una sola línea en `Program.cs`."

## Comandos
```bash
# Restaurar y compilar (desde la carpeta 07-solid-antes-y-despues)
dotnet restore
dotnet build

# Ver la demo antes vs después de los 5 principios
dotnet run --project src/Solid

# Correr los 24 tests
dotnet test

# Correr solo los tests de un principio
dotnet test --filter "FullyQualifiedName~D_InversionDependencias"
```
