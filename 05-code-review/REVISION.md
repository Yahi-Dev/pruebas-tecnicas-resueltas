# Revisión del PR "Pago de cuotas de préstamo con tarjeta"

**Archivos:** [pr/src/Pagos/PagoService.cs](pr/src/Pagos/PagoService.cs), [pr/src/Pagos/PagosController.cs](pr/src/Pagos/PagosController.cs), [pr/src/Pagos/Models/](pr/src/Pagos/Models/)
**Veredicto:** **Cambios solicitados.** No se puede mezclar: hay secretos de producción en el código, inyección SQL, datos de tarjeta en logs y en la base de datos, y caminos en los que se cobra al cliente pero el sistema responde que falló.

Gracias por el PR: el flujo de negocio está claro (validar límite → cobrar → registrar → rebajar saldo → avisar) y el logger ya viene inyectado. Los comentarios van ordenados por gravedad. Los **críticos** bloquean el merge; los **altos** son bugs que van a pasar en producción; los **medios** son de diseño y rendimiento; los **bajos** son de estilo.

## Crítico (bloquea el merge)

**1. Secretos de producción en el código** · [PagoService.cs:12](pr/src/Pagos/PagoService.cs#L12) y [:14](pr/src/Pagos/PagoService.cs#L14)
La cadena de conexión trae usuario y clave de `sqlprod01`, y la API key es la de producción de la pasarela. Quedan en el historial de git para siempre (borrarlos en otro commit no alcanza) y cualquiera con acceso al repo puede cobrar o leer la base.
> **Sugerencia:** rotar **hoy** la clave de `app_pagos` y la API key. Leer todo de configuración con Options (`IOptions<PasarelaOptions>`, `GetConnectionString("Pagos")`) y guardar los valores en user-secrets en local y en Key Vault / variables de entorno en el servidor.

**2. Inyección SQL** · [PagoService.cs:57-59](pr/src/Pagos/PagoService.cs#L57-L59)
`numeroTarjeta` y `cvv` vienen del body del request y se pegan dentro del `INSERT`. Con una comilla el atacante cierra el texto, completa el `VALUES` y agrega lo que quiera (`...); DROP TABLE Pagos; --`).
> **Sugerencia:** parámetros siempre, aunque el dato "parezca" seguro:
> ```csharp
> await conexion.ExecuteAsync(
>     "INSERT INTO Pagos (Id, ClienteId, PrestamoId, Ultimos4Tarjeta, Monto, Comision, FechaUtc) VALUES (@Id, @ClienteId, @PrestamoId, @Ultimos4Tarjeta, @Monto, @Comision, @FechaUtc)",
>     pago, transaccion);
> ```
> Lo mismo en [:63](pr/src/Pagos/PagoService.cs#L63), [:90](pr/src/Pagos/PagoService.cs#L90), [:109](pr/src/Pagos/PagoService.cs#L109) y [:165](pr/src/Pagos/PagoService.cs#L165): con `int` no hay inyección, pero cada valor distinto genera un plan nuevo en SQL Server y el código queda listo para que alguien cambie el tipo mañana.

**3. Número de tarjeta y CVV guardados en la base de datos** · [PagoService.cs:57-58](pr/src/Pagos/PagoService.cs#L57-L58)
PCI DSS prohíbe guardar el CVV después de la autorización, y el número completo solo puede guardarse cifrado y con controles que este sistema no tiene. Es motivo de multa y de perder la certificación con las marcas.
> **Sugerencia:** guardar solo los últimos 4 dígitos y el código de autorización de la pasarela. Si hace falta volver a cobrar, se usa el token que devuelve la pasarela, nunca el número.

**4. Tarjeta y CVV en los logs** · [PagoService.cs:31](pr/src/Pagos/PagoService.cs#L31), [:49](pr/src/Pagos/PagoService.cs#L49), [:142](pr/src/Pagos/PagoService.cs#L142)
Los logs se copian a herramientas de monitoreo, los lee soporte y se guardan meses. La línea 31 escribe tarjeta + CVV en cada pago; la 142 escribe la respuesta completa de la pasarela, que puede traer datos de la tarjeta.
> **Sugerencia:** loguear solo la tarjeta enmascarada (`**** 1111`) y con plantilla estructurada, no interpolación:
> `_logger.LogInformation("Cobrando {Total} a la tarjeta {Tarjeta}", total, Tarjeta.Enmascarar(numero));`

**5. Cualquiera puede pagar o ver pagos a nombre de otro cliente (IDOR)** · [PagosController.cs:17-21](pr/src/Pagos/PagosController.cs#L17-L21) y [:31-35](pr/src/Pagos/PagosController.cs#L31-L35)
No hay `[Authorize]`, el `ClienteId` del pago viene del body y el del historial de la URL: `GET api/pagos/123` devuelve los pagos del cliente 123 a quien lo pida. Además el servicio no revisa que el préstamo sea de ese cliente.
> **Sugerencia:** `[Authorize]` en el controller, sacar el cliente del token (`User.FindFirst("cliente_id")`) y validar en la consulta que el préstamo le pertenece: `WHERE p.Id = @PrestamoId AND p.ClienteId = @ClienteId`.

## Alto (bugs que van a pasar en producción)

**6. Se cobra pero se responde "No se pudo procesar el pago"** · [PagoService.cs:72-80](pr/src/Pagos/PagoService.cs#L72-L80) y [:168](pr/src/Pagos/PagoService.cs#L168)
Después de cobrar y guardar, si el cliente no tiene email (`NULL`) o no existe, `x.ToString()!` lanza `NullReferenceException`; el `catch` general la atrapa y el método devuelve `false`. El cliente ve "no se pudo procesar", vuelve a pagar y se le cobra dos veces.
> **Sugerencia:** el correo es secundario: va en su propio `try/catch` con log (o mejor, a una cola), y nunca cambia el resultado de un pago que ya se cobró.

**7. Doble cobro con reintentos o doble clic (sin idempotencia)** · [PagosController.cs:18](pr/src/Pagos/PagosController.cs#L18) y [PagoService.cs:44](pr/src/Pagos/PagoService.cs#L44)
Si el cliente da dos veces al botón o el móvil reintenta por un timeout, se procesan dos pagos. Y el id de transacción sale de `new Random().Next(100000, 999999)`: solo hay 900,000 valores, así que con unos 1,100 pagos ya hay 50 % de probabilidad de repetir uno (paradoja del cumpleaños), y es predecible.
> **Sugerencia:** pedir un header `Idempotency-Key`, guardarlo con un índice único y, si ya existe, devolver el resultado original sin cobrar. Mandar la misma clave a la pasarela. Ids con `Guid.NewGuid()`.

**8. INSERT y UPDATE sin transacción** · [PagoService.cs:54-67](pr/src/Pagos/PagoService.cs#L54-L67)
Si el `UPDATE` del saldo falla (timeout, bloqueo), el pago queda registrado pero el préstamo sigue debiendo lo mismo.
> **Sugerencia:** las dos instrucciones dentro de una `SqlTransaction` (o `TransactionScope` / `BeginTransactionAsync` en EF): todo o nada. Y si la base falla **después** de cobrar, el reintento con la misma clave de idempotencia lo arregla sin volver a cobrar.

**9. `double` para dinero** · [PagoService.cs:29](pr/src/Pagos/PagoService.cs#L29), [:35-36](pr/src/Pagos/PagoService.cs#L35-L36), [PagoRequest.cs:11](pr/src/Pagos/Models/PagoRequest.cs#L11), [PagoDto.cs:8](pr/src/Pagos/Models/PagoDto.cs#L8)
`double` es binario: `0.1 + 0.2 = 0.30000000000000004`, y las comisiones no cuadran al centavo en la conciliación. Además, al concatenar un `double` en el SQL se usa la cultura del servidor: en un servidor con cultura `es-ES`, `1234.5` se escribe `1234,5` y el `INSERT` se rompe o guarda otro valor.
> **Sugerencia:** `decimal` en C# y `DECIMAL(18,2)` en la base; redondeo explícito con `Math.Round(valor, 2, MidpointRounding.AwayFromZero)`. Si la columna ya es `DECIMAL`, el cast `(double)reader["Monto"]` de la [línea 98](pr/src/Pagos/PagoService.cs#L98) lanza `InvalidCastException`.

**10. No se valida la entrada** · [PagoService.cs:29-42](pr/src/Pagos/PagoService.cs#L29-L42)
Un monto negativo genera una comisión negativa y el `UPDATE` **aumenta** la deuda (`SaldoPendiente - (-1000)`). Tampoco se valida tarjeta (Luhn), CVV, vencimiento, que el monto no pase del saldo pendiente ni que el préstamo exista: todo eso termina en la pasarela o en la base.
> **Sugerencia:** validar todo antes de tocar dinero y responder 400 con la lista de errores (FluentValidation o un validador propio). Pasar el límite de 500,000 a una constante o a configuración.

**11. Conexiones que no se cierran** · [PagoService.cs:54](pr/src/Pagos/PagoService.cs#L54), [:88](pr/src/Pagos/PagoService.cs#L88), [:107](pr/src/Pagos/PagoService.cs#L107), [:163](pr/src/Pagos/PagoService.cs#L163)
Si algo lanza una excepción entre `Open()` y `Close()`, la conexión queda abierta. Con carga se agota el pool: `Timeout expired. The timeout period elapsed prior to obtaining a connection from the pool`. El `SqlDataReader` de la línea 91 tampoco se libera.
> **Sugerencia:** `await using var conexion = new SqlConnection(...)` (y `await using` para el reader y los comandos).

**12. `new HttpClient()` en cada pago** · [PagoService.cs:134](pr/src/Pagos/PagoService.cs#L134)
Cada instancia abre sus propios sockets, que quedan en `TIME_WAIT` al terminar. Con carga: `SocketException: Only one usage of each socket address...`. Tampoco tiene timeout (el default es 100 s) ni revisa el código HTTP.
> **Sugerencia:** cliente tipado con `IHttpClientFactory` (`services.AddHttpClient<IPasarelaPagos, PasarelaPagosHttp>(...)`) con `BaseAddress`, header de autorización y `Timeout` desde configuración; `EnsureSuccessStatusCode()` o revisar el estado.

**13. `.Result` bloquea hilos** · [PagoService.cs:140-141](pr/src/Pagos/PagoService.cs#L140-L141)
Cada pago bloquea un hilo del pool mientras espera a la pasarela; con varios pagos a la vez el pool se agota y toda la API se pone lenta. Las excepciones llegan envueltas en `AggregateException`.
> **Sugerencia:** `async`/`await` de punta a punta (controller incluido) y pasar el `CancellationToken`.

**14. `async void` en el envío del comprobante** · [PagoService.cs:171-177](pr/src/Pagos/PagoService.cs#L171-L177)
Nadie espera ese método: si el SMTP falla, la excepción no la atrapa ningún `try/catch` y puede tumbar el proceso. `SmtpClient` y `MailMessage` tampoco se liberan, y el puerto 25 sin TLS manda el correo en texto plano.
> **Sugerencia:** `async Task` con `await`, `using` para los dos objetos y la configuración del servidor en Options. Mejor todavía: dejar el aviso en una cola (outbox) y enviarlo fuera del request.

**15. Error de la pasarela tratado como "rechazado"** · [PagoService.cs:147-159](pr/src/Pagos/PagoService.cs#L147-L159)
El `catch` vacío convierte cualquier problema (JSON distinto, campo `codigo` que no viene, 500 con HTML) en `false`. Pero un error técnico no es un rechazo: la pasarela pudo haber cobrado. Decirle al cliente "rechazado" lo invita a pagar otra vez.
> **Sugerencia:** deserializar a un record tipado (`record RespuestaPasarela(string Codigo, string Autorizacion, string Mensaje)`), distinguir "rechazado" (código distinto de `00`) de "no sé qué pasó" (excepción → 502 y conciliación), y loguear con la excepción.

**16. Estado estático compartido** · [PagoService.cs:16-17](pr/src/Pagos/PagoService.cs#L16-L17) y [:69-70](pr/src/Pagos/PagoService.cs#L69-L70)
`TotalProcesados++` y `List<string>.Add` desde varias peticiones a la vez no son thread-safe (se pierden conteos o salta `IndexOutOfRangeException` dentro de la lista). La lista crece sin límite (fuga de memoria), se pierde al reiniciar y con dos servidores cada uno cuenta lo suyo.
> **Sugerencia:** borrarlo. Si se necesita la cifra del día, es un `SELECT COUNT(*) ... WHERE FechaUtc >= @hoy` o una métrica (`System.Diagnostics.Metrics`).

**17. El controller responde 200 OK cuando falla** · [PagosController.cs:23-28](pr/src/Pagos/PagosController.cs#L23-L28)
El front, el móvil y el monitoreo solo miran el código HTTP: un fallo con 200 no lo detecta nadie.
> **Sugerencia:** 200 con el id del pago y la autorización; 400 si la solicitud es inválida; 422 si la pasarela rechaza; 502 si la pasarela falla. Con `ProblemDetails`.

## Medio (diseño y rendimiento)

**18. N+1 en el historial** · [PagoService.cs:105-112](pr/src/Pagos/PagoService.cs#L105-L112)
Una conexión y una consulta por cada pago para traer la descripción del préstamo: 200 pagos = 201 consultas. Y no hay paginación: un cliente con años de pagos trae todo.
> **Sugerencia:** un solo `SELECT ... FROM Pagos pa JOIN Prestamos p ON p.Id = pa.PrestamoId WHERE pa.ClienteId = @ClienteId ORDER BY pa.FechaUtc DESC OFFSET @Salto ROWS FETCH NEXT @Tamano ROWS ONLY`, con tope de tamaño de página.

**19. La clase hace de todo (SRP) y no se puede probar (DIP)** · [PagoService.cs:10](pr/src/Pagos/PagoService.cs#L10)
Valida, calcula comisiones, llama por HTTP, escribe SQL, manda correos y lleva estadísticas. Sin interfaces no hay forma de probar el flujo sin una base, una pasarela y un SMTP reales; por eso el PR no trae tests.
> **Sugerencia:** `PagoService` solo orquesta y depende de `IPasarelaPagos`, `IPagoRepository` e `INotificador`; las implementaciones van en Infrastructure. Así se prueba con Moq.

**20. `switch` de comisiones por string (OCP)** · [PagoService.cs:117-130](pr/src/Pagos/PagoService.cs#L117-L130)
Agregar una marca obliga a tocar el servicio de pagos, y `"visa"` en minúscula cae en el `default`. El `throw new Exception(...)` genérico ([línea 128](pr/src/Pagos/PagoService.cs#L128)) lo atrapa el `catch` general y llega al cliente como "no se pudo procesar".
> **Sugerencia:** `enum TipoTarjeta` en el request (el binding rechaza valores inválidos) y una clase por marca detrás de `IComisionTarjeta`; registrar una línea por marca en DI.

**21. Método con 7 parámetros primitivos** · [PagoService.cs:29](pr/src/Pagos/PagoService.cs#L29)
Es fácil cruzar `clienteId` con `prestamoId` o `cvv` con `vencimiento` sin que el compilador avise.
> **Sugerencia:** un record `SolicitudPago` (con `ToString()` que enmascare la tarjeta).

**22. `catch (Exception)` que pierde el stack trace** · [PagoService.cs:77-81](pr/src/Pagos/PagoService.cs#L77-L81)
`LogError("..." + ex.Message)` no guarda la excepción, y devolver `false` para todo mezcla "monto inválido", "tarjeta rechazada" y "se cayó la base".
> **Sugerencia:** devolver un resultado con estado (`Aprobado` / `Rechazado` / `Invalido`), dejar que lo inesperado llegue al middleware de errores, y loguear siempre con `_logger.LogError(ex, "...")`.

**23. Hora local del servidor** · [PagoService.cs:59](pr/src/Pagos/PagoService.cs#L59)
`DateTime.Now` depende de la zona horaria del servidor (y del contenedor). Mezclar horas locales de varios servidores rompe los reportes y la conciliación.
> **Sugerencia:** guardar en UTC (`FechaUtc`) e inyectar `TimeProvider` para poder fijar la hora en los tests.

## Bajo (estilo y nombres)

**24. Nombres que no dicen nada** · [PagoService.cs:84](pr/src/Pagos/PagoService.cs#L84) (`x`), [:86](pr/src/Pagos/PagoService.cs#L86) (`tmp`), [:141](pr/src/Pagos/PagoService.cs#L141) (`data2`), [:147](pr/src/Pagos/PagoService.cs#L147) (`Proc`), `cn`, `cmd2`, `sql2`.
> **Sugerencia:** `clienteId`, `pagos`, `respuestaJson`, `EsAprobado`, `conexion`.

**25. Controller acoplado a la clase concreta** · [PagosController.cs:10](pr/src/Pagos/PagosController.cs#L10)
> **Sugerencia:** depender de `IPagoService`.

**26. Cast que puede fallar en silencio** · [PagoService.cs:110](pr/src/Pagos/PagoService.cs#L110)
Si el préstamo no tiene descripción (`NULL`), `(string)ExecuteScalar()` lanza `InvalidCastException` con `DBNull`; si no existe, queda `null` en una propiedad que no admite null. Con el JOIN del punto 18 desaparece.

## Lo que pedí agregar
- Tests del servicio con la pasarela, la base y el correo falsos: aprobado, rechazado, idempotencia, monto mayor al saldo, préstamo de otro cliente, falla del correo.
- Índice único en `Pagos.ClaveIdempotencia` y columnas `Ultimos4Tarjeta`, `CodigoAutorizacion`, `FechaUtc`.
- Descripción del PR con cómo probarlo y el script de la base.

La versión corregida de todo esto está en [corregido/](corregido/): cada punto se puede buscar ahí por su nombre (`Idempotency-Key`, `Enmascarar`, `RegistrarAprobadoAsync`, `IComisionTarjeta`...), y [corregido/tests/](corregido/tests/) tiene un test por cada comportamiento importante.
