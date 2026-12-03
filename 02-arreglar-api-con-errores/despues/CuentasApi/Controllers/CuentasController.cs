// PARA USAR ESTE ARCHIVO
// Qué hace: endpoints de cuentas ya corregidos: listado sin N+1, búsqueda parametrizada, depósito y retiro atómicos,
//           códigos HTTP correctos y saldo en dólares async.
// Dónde va: Controllers/
// Depende de: AppDbContext, IAuditoriaService, ITasaCambioService, Dtos/CuentaDtos.cs.
// Registrar: builder.Services.AddControllers(); y app.MapControllers(); en Program.cs

using CuentasApi.Data;
using CuentasApi.Dtos;
using CuentasApi.Models;
using CuentasApi.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CuentasApi.Controllers;

[ApiController]
[Route("api/cuentas")]
public class CuentasController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly IAuditoriaService _auditoria;
    private readonly ITasaCambioService _tasaCambio;
    private readonly ILogger<CuentasController> _logger;

    public CuentasController(
        AppDbContext db,
        IAuditoriaService auditoria,
        ITasaCambioService tasaCambio,
        ILogger<CuentasController> logger)
    {
        _db = db;
        _auditoria = auditoria;
        _tasaCambio = tasaCambio;
        _logger = logger;
    }

    [HttpGet]
    public async Task<ActionResult<List<CuentaResumenDto>>> Listar(CancellationToken ct)
    {
        // OJO (error 4): antes traía las cuentas y, dentro del foreach, hacía una consulta para el cliente y otra para
        // las transacciones de cada cuenta: 1 + 2N consultas (N+1). Con Select al DTO, EF arma UNA sola consulta
        // con JOIN y trae solo las columnas que usa. En el log de EF sale un único SELECT.
        var cuentas = await _db.Cuentas
            .OrderBy(c => c.Id)
            .Select(c => new CuentaResumenDto(
                c.Id,
                c.Numero,
                c.Saldo,
                c.Cliente.Nombre,
                c.Transacciones
                    .OrderByDescending(t => t.Fecha)
                    .Take(3)
                    .Select(t => new TransaccionDto(t.Id, t.Tipo, t.Monto, t.Fecha))
                    .ToList()))
            .ToListAsync(ct);

        return Ok(cuentas);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<CuentaDetalleDto>> ObtenerPorId(int id, CancellationToken ct)
    {
        var cuenta = await _db.Cuentas
            .AsNoTracking()
            .Include(c => c.Cliente)
            .FirstOrDefaultAsync(c => c.Id == id, ct);

        // OJO (error 6): antes no se validaba el null: con un id que no existe, cuenta.Id lanzaba NullReferenceException
        // y el cliente recibía un 500 por algo que es un 404. FirstOrDefault y Find pueden devolver null: valida
        // siempre antes de usarlo (el warning CS8602 del compilador lo estaba avisando).
        if (cuenta is null)
            return NotFound();

        return Ok(new CuentaDetalleDto(cuenta.Id, cuenta.Numero, cuenta.Saldo, cuenta.Cliente.Nombre));
    }

    [HttpGet("buscar")]
    public async Task<ActionResult<List<CuentaDetalleDto>>> Buscar([FromQuery] string titular, CancellationToken ct)
    {
        // OJO (error 5): antes el SQL se armaba concatenando lo que escribe el usuario ("... LIKE '%" + titular + "%'").
        // Con titular = x' OR 1=1 -- devolvía todas las cuentas del banco. FromSql recibe un string interpolado y
        // convierte cada {valor} en un parámetro (@p0): el texto del usuario nunca se mezcla con el SQL.
        // OJO: FromSqlRaw + concatenación = inyección. Si no necesitas SQL crudo, mejor LINQ:
        // .Where(c => c.Cliente.Nombre.Contains(titular)), que también va parametrizado.
        var patron = $"%{titular}%";

        var cuentas = await _db.Cuentas
            .FromSql($"SELECT c.* FROM Cuentas c INNER JOIN Clientes cl ON cl.Id = c.ClienteId WHERE cl.Nombre LIKE {patron}")
            .AsNoTracking()
            .Include(c => c.Cliente)
            .ToListAsync(ct);

        return Ok(cuentas.Select(c => new CuentaDetalleDto(c.Id, c.Numero, c.Saldo, c.Cliente.Nombre)).ToList());
    }

    [HttpPost("{id:int}/depositar")]
    public async Task<ActionResult<MovimientoResultadoDto>> Depositar(int id, MovimientoDto dto, CancellationToken ct)
    {
        // OJO (error 7): antes respondía 200 OK con { error } y quien llamaba lo tomaba como éxito; y 400 si la cuenta
        // no existía. Ahora: 400 si el dato viene mal, 404 si la cuenta no existe, 409 si no alcanza el saldo.
        if (dto.Monto <= 0)
            return Problem(statusCode: StatusCodes.Status400BadRequest, title: "El monto debe ser mayor que cero.");

        // OJO (error 9): antes se leía el saldo, se sumaba en C# y se guardaba. Dos depósitos a la vez leían el mismo
        // saldo y uno pisaba al otro (se perdía un depósito). ExecuteUpdateAsync manda un solo
        // UPDATE ... SET Saldo = Saldo + @monto: la suma la hace la BD sobre el valor actual.
        // La transacción junta el UPDATE, el movimiento y la auditoría: o se guarda todo o nada.
        // OJO: con SQL Server y EnableRetryOnFailure, envuelve esto en _db.Database.CreateExecutionStrategy().ExecuteAsync(...).
        await using var tx = await _db.Database.BeginTransactionAsync(ct);

        var filas = await _db.Cuentas
            .Where(c => c.Id == id)
            .ExecuteUpdateAsync(s => s.SetProperty(c => c.Saldo, c => c.Saldo + dto.Monto), ct);

        if (filas == 0)
            return NotFound();

        _db.Transacciones.Add(new Transaccion { CuentaId = id, Tipo = "Deposito", Monto = dto.Monto, Fecha = DateTime.UtcNow });
        await _db.SaveChangesAsync(ct);

        // OJO (error 1): antes era _auditoria.Registrar(...) (async void, nadie lo esperaba). Ahora se espera con await
        // y queda dentro de la transacción: si la auditoría falla, el depósito se deshace.
        await _auditoria.RegistrarAsync($"Deposito de {dto.Monto} en la cuenta {id}", ct);

        var saldo = await LeerSaldoAsync(id, ct);
        await tx.CommitAsync(ct);

        return Ok(new MovimientoResultadoDto(id, saldo));
    }

    [HttpPost("{id:int}/retirar")]
    public async Task<ActionResult<MovimientoResultadoDto>> Retirar(int id, MovimientoDto dto, CancellationToken ct)
    {
        // OJO (error 7): 400 con ProblemDetails, no 200 con { error }.
        if (dto.Monto <= 0)
            return Problem(statusCode: StatusCodes.Status400BadRequest, title: "El monto debe ser mayor que cero.");

        await using var tx = await _db.Database.BeginTransactionAsync(ct);

        // OJO (error 9): corrección de la condición de carrera. Antes: if (cuenta.Saldo < monto) ... cuenta.Saldo -= monto.
        // Entre leer y guardar, otra petición podía retirar también: las dos pasaban la validación y el saldo quedaba
        // negativo. Ahora la validación va en el WHERE del UPDATE (Saldo >= monto): la BD valida y descuenta en un
        // solo paso atómico. Elegí esto y no un token de concurrencia ([Timestamp] RowVersion) porque no hay que
        // reintentar ni manejar DbUpdateConcurrencyException; el token conviene cuando se editan varias columnas.
        var filas = await _db.Cuentas
            .Where(c => c.Id == id && c.Saldo >= dto.Monto)
            .ExecuteUpdateAsync(s => s.SetProperty(c => c.Saldo, c => c.Saldo - dto.Monto), ct);

        if (filas == 0)
        {
            // OJO (error 7): 0 filas = la cuenta no existe (404) o no le alcanza el saldo (409). Se distingue aparte.
            var existe = await _db.Cuentas.AnyAsync(c => c.Id == id, ct);
            return existe
                ? Problem(statusCode: StatusCodes.Status409Conflict, title: "Saldo insuficiente.")
                : NotFound();
        }

        _db.Transacciones.Add(new Transaccion { CuentaId = id, Tipo = "Retiro", Monto = -dto.Monto, Fecha = DateTime.UtcNow });
        await _db.SaveChangesAsync(ct);

        // OJO (error 1): auditoría con await, dentro de la misma transacción.
        await _auditoria.RegistrarAsync($"Retiro de {dto.Monto} en la cuenta {id}", ct);

        var saldo = await LeerSaldoAsync(id, ct);
        await tx.CommitAsync(ct);

        return Ok(new MovimientoResultadoDto(id, saldo));
    }

    [HttpGet("{id:int}/saldo-usd")]
    public async Task<ActionResult<SaldoUsdDto>> SaldoEnDolares(int id, CancellationToken ct)
    {
        var cuenta = await _db.Cuentas.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id, ct);
        if (cuenta is null)
            return NotFound();

        // OJO (error 11): antes la acción era síncrona y hacía _tasaCambio.ObtenerTasaUsdAsync().Result.
        // .Result bloquea un hilo del pool mientras espera la red; con carga se agotan los hilos y todo se pone lento
        // (en ASP.NET clásico o WinForms es un deadlock). Async de punta a punta: async Task + await.
        decimal tasa;
        try
        {
            tasa = await _tasaCambio.ObtenerTasaUsdAsync(ct);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            // OJO (error 8): se capturan solo los errores esperables de la llamada HTTP (caída o timeout), se registran
            // con el detalle y se responde 503. Nunca catch vacío: un error escondido termina mostrando un saldo falso.
            _logger.LogError(ex, "No se pudo obtener la tasa del dólar para la cuenta {CuentaId}", id);
            return Problem(
                statusCode: StatusCodes.Status503ServiceUnavailable,
                title: "El servicio de tasas no está disponible. Intenta más tarde.");
        }

        return Ok(new SaldoUsdDto(cuenta.Id, cuenta.Saldo, tasa, Math.Round(cuenta.Saldo / tasa, 2)));
    }

    private Task<decimal> LeerSaldoAsync(int id, CancellationToken ct) =>
        _db.Cuentas.Where(c => c.Id == id).Select(c => c.Saldo).SingleAsync(ct);
}
