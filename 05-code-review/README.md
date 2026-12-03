# 05 - Code review de un pull request

## Enunciado
> Un compañero abrió un pull request con el servicio de pago de cuotas de préstamo con tarjeta (unas 180 líneas). Revísalo como lo haría un desarrollador senior: seguridad, rendimiento, nombres, SOLID y manejo de errores. Deja los comentarios ordenados por gravedad, explica el impacto de cada uno y propone cómo arreglarlo.

`pr/` es el código tal como llegó (compila y no trae tests). [REVISION.md](REVISION.md) es la revisión: 26 comentarios con archivo y línea. `corregido/` es cómo queda el módulo aplicando los comentarios, con 28 tests.

## Copiar y pegar en 7 pasos
Así hago la revisión en la prueba (en orden de lo que más daño hace):
1. Leo qué hace el PR y compilo (`dotnet build`): los warnings ya son comentarios.
2. **Pasada de seguridad** con Ctrl+F: `Password`, `ApiKey`, `Secret`, `" + ` y `$"` dentro de SQL, logs con datos personales o de tarjeta, falta de `[Authorize]`, ids de cliente que vienen del body o de la URL.
3. **Pasada de dinero y datos**: `double`/`float` para montos, redondeo, transacciones (dos escrituras sin "todo o nada"), idempotencia (doble clic = doble cobro), `DateTime.Now`.
4. **Pasada de recursos y async**: `new HttpClient()`, `new SqlConnection` sin `using`, `.Result`/`.Wait()`, `async void`, `static` que cambia, `catch` vacíos o que pierden la excepción.
5. **Pasada de diseño**: clase que hace de todo (SRP), `switch` por tipo (OCP), dependencias concretas sin interfaz (DIP), N+1, falta de paginación, nombres como `x`, `tmp`, `Proc`.
6. Escribo cada comentario con el formato de [REVISION.md](REVISION.md): **dónde** (archivo:línea), **qué pasa**, **por qué importa** (el impacto real, con el error o el escenario) y **sugerencia** con código corto. Ordeno por gravedad y empiezo con el veredicto.
7. Si además piden corregir, copio la estructura de [corregido/](corregido/): controller delgado → servicio que orquesta → interfaces → infraestructura, y tests con Moq.

## Archivos clave
| Archivo | Para qué sirve | Qué tocar si lo reutilizo |
|---|---|---|
| [pr/src/Pagos/PagoService.cs](pr/src/Pagos/PagoService.cs) | El código del PR, sin pistas en los comentarios (para practicar). | Nada: es el ejercicio. |
| [pr/src/Pagos/PagosController.cs](pr/src/Pagos/PagosController.cs) | Controller del PR: sin `[Authorize]` y 200 OK aunque falle. | Nada. |
| [REVISION.md](REVISION.md) | La revisión: 5 críticos, 12 altos, 6 medios y 3 bajos, cada uno con línea, impacto y sugerencia. | Úsalo como plantilla de tus comentarios. |
| [corregido/src/Pagos.Corregido/Application/PagoService.cs](corregido/src/Pagos.Corregido/Application/PagoService.cs) | Flujo corregido: validar → idempotencia → préstamo del cliente → cobrar → guardar en transacción → avisar sin romper. | Los pasos de tu flujo. |
| [corregido/src/Pagos.Corregido/Application/SolicitudPagoValidator.cs](corregido/src/Pagos.Corregido/Application/SolicitudPagoValidator.cs) | Validación antes de tocar dinero: clave, ids, monto, Luhn, CVV, vencimiento. | `MontoMaximo` y las reglas. |
| [corregido/src/Pagos.Corregido/Application/Comisiones.cs](corregido/src/Pagos.Corregido/Application/Comisiones.cs) | Una clase por marca (OCP) y calculadora con redondeo a centavos. | Porcentajes. |
| [corregido/src/Pagos.Corregido/Application/Interfaces.cs](corregido/src/Pagos.Corregido/Application/Interfaces.cs) | `IPasarelaPagos`, `IPagoRepository`, `INotificador` (DIP) y `PagoDuplicadoException`. | Métodos que necesite tu servicio. |
| [corregido/src/Pagos.Corregido/Domain/Tarjeta.cs](corregido/src/Pagos.Corregido/Domain/Tarjeta.cs) | Luhn, últimos 4 y `Enmascarar` para logs. | Nada. |
| [corregido/src/Pagos.Corregido/Infrastructure/PagoRepository.cs](corregido/src/Pagos.Corregido/Infrastructure/PagoRepository.cs) | Dapper con parámetros, INSERT + UPDATE en transacción, error 2601/2627 → `PagoDuplicadoException`, historial con JOIN y `OFFSET/FETCH`. | Tablas y columnas. |
| [corregido/src/Pagos.Corregido/Infrastructure/PasarelaPagosHttp.cs](corregido/src/Pagos.Corregido/Infrastructure/PasarelaPagosHttp.cs) | Cliente tipado async con header `Idempotency-Key`. | Ruta y formato de tu pasarela. |
| [corregido/src/Pagos.Corregido/Infrastructure/NotificadorCorreo.cs](corregido/src/Pagos.Corregido/Infrastructure/NotificadorCorreo.cs) | Correo con `async Task`, `using` y TLS. | Servidor y texto. |
| [corregido/src/Pagos.Corregido/Infrastructure/CrearTablas.sql](corregido/src/Pagos.Corregido/Infrastructure/CrearTablas.sql) | Tablas con `DECIMAL(18,2)`, fechas UTC, sin CVV, índice único de la clave de idempotencia. | Nombres. |
| [corregido/src/Pagos.Corregido/PagosServiceCollectionExtensions.cs](corregido/src/Pagos.Corregido/PagosServiceCollectionExtensions.cs) | `AddPagos`: Options, `HttpClient` tipado, comisiones, `TimeProvider`, repositorio y servicio. Trae la configuración de ejemplo en el comentario. | Secciones de configuración. |
| [corregido/src/Pagos.Corregido/Api/PagosController.cs](corregido/src/Pagos.Corregido/Api/PagosController.cs) | `[Authorize]`, cliente sacado del token, `Idempotency-Key` y un código HTTP por resultado. | Nombre del claim. |
| [corregido/tests/Pagos.Corregido.Tests/](corregido/tests/Pagos.Corregido.Tests/) | 28 tests: aprobado, idempotencia, rechazo, saldo, préstamo ajeno, correo caído, carrera con la misma clave, comisiones, validaciones, Luhn. | Tus casos. |

## Si da error
| Error | Causa | Solución |
|---|---|---|
| `CS0246: The type or namespace name 'ControllerBase' could not be found` | Una librería de clases no trae ASP.NET Core. | `<FrameworkReference Include="Microsoft.AspNetCore.App" />` en el `.csproj` (ya está en los dos proyectos). |
| `Unable to resolve service for type 'System.TimeProvider'` | Falta registrar el reloj. | `services.AddSingleton(TimeProvider.System);` (lo hace `AddPagos`). |
| `An item with the same key has already been added. Key: Visa` | Dos clases de comisión registradas para la misma marca. | Una sola `IComisionTarjeta` por marca. |
| `No hay comisión registrada para Amex` | Falta registrar la clase de esa marca. | `services.AddSingleton<IComisionTarjeta, ComisionAmex>();` |
| `Cannot insert duplicate key row ... UX_Pagos_ClaveIdempotencia` (2601) sin atrapar | Se llamó al repositorio sin el `catch (SqlException ex) when (ex.Number is 2601 or 2627)`. | Usar `RegistrarAprobadoAsync` tal como está: lo convierte en `PagoDuplicadoException`. |
| `The JSON value could not be converted to Pagos.Corregido.Domain.TipoTarjeta` | El front mandó una marca que no está en el enum (por ejemplo `"Diners"`). | Agregar la marca al enum y su clase de comisión, o corregir el valor que manda el front (acepta `"Visa"`, `"visa"`, `"AMEX"`...). |
| 403 en todos los endpoints corregidos | El token no trae el claim `cliente_id`. | Cambiar `ClaimClienteId` en el controller por el nombre del claim de tu token. |
| Un test con Moq falla con `Expected invocation on the mock once, but was 0 times` | El `Setup` no coincide con los argumentos reales (otro id, otra clave). | Usar `It.IsAny<T>()` o revisar los valores; `VerifyNoOtherCalls()` ayuda a ver qué se llamó. |

## Cómo lo explico al evaluador
- Revisé en pasadas por gravedad: primero seguridad (secretos en el código, inyección SQL, datos de tarjeta en logs y en la base, y un IDOR que deja ver pagos ajenos), después lo que pierde dinero y por último diseño y estilo.
- Los bugs más graves eran de negocio: con un email vacío el sistema cobraba y respondía "no se pudo procesar", y sin idempotencia un doble clic cobraba dos veces; por eso pedí `Idempotency-Key`, transacción y que el correo nunca cambie el resultado del pago.
- Cada comentario dice dónde, qué pasa, por qué importa y una sugerencia concreta, porque una revisión tiene que poder accionarse y no solo señalar.
- En la versión corregida separé responsabilidades con interfaces (SRP y DIP), cambié el `switch` de comisiones por una clase por marca (OCP) y dejé tests con Moq que prueban cada caso sin base de datos ni red.

## Comandos
```bash
cd 05-code-review
dotnet build CodeReview.sln            # compila el PR y la versión corregida, 0 warnings
dotnet test CodeReview.sln             # 28 tests de la versión corregida
dotnet test --filter "FullyQualifiedName~PagoServiceTests"     # solo los del flujo de pago

# Script de las tablas de la versión corregida (opcional; los tests no lo necesitan)
sqlcmd -S "(localdb)\MSSQLLocalDB" -Q "CREATE DATABASE Pagos"
sqlcmd -S "(localdb)\MSSQLLocalDB" -d Pagos -i corregido/src/Pagos.Corregido/Infrastructure/CrearTablas.sql
```
