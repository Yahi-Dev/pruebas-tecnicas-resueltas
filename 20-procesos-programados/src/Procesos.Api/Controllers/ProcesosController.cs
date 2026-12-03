// PARA USAR ESTE ARCHIVO
// Qué hace: endpoints para ver el efecto de los procesos y lanzarlos a mano.
//   GET  api/cuentas                        cuentas de ahorro (el saldo sube con los intereses)
//   GET  api/prestamos                      préstamos con estado y días de atraso
//   GET  api/procesos/ejecuciones           últimas 20 ejecuciones (bitácora)
//   POST api/procesos/intereses             corre el cálculo de intereses ahora (idempotente)
//   POST api/procesos/prestamos-vencidos    encola el trabajo de Hangfire y devuelve 202 con el id
// Dónde va: Controllers/

using Hangfire;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Procesos.Api.Datos;
using Procesos.Api.Procesos;

namespace Procesos.Api.Controllers;

[ApiController]
[Route("api")]
public class ProcesosController(AppDbContext db, TimeProvider reloj) : ControllerBase
{
    [HttpGet("cuentas")]
    public async Task<List<CuentaAhorro>> Cuentas(CancellationToken ct) =>
        await db.Cuentas.AsNoTracking().OrderBy(c => c.Id).ToListAsync(ct);

    [HttpGet("prestamos")]
    public async Task<IEnumerable<PrestamoDto>> Prestamos(CancellationToken ct)
    {
        var hoy = DateOnly.FromDateTime(reloj.GetLocalNow().DateTime);
        var prestamos = await db.Prestamos.AsNoTracking().OrderBy(p => p.Id).ToListAsync(ct);
        return prestamos.Select(p => new PrestamoDto(p.Id, p.Numero, p.Cliente, p.SaldoPendiente, p.FechaVencimiento, p.Estado,
            DiasAtraso: p.Estado == EstadoPrestamo.Vencido ? hoy.DayNumber - p.FechaVencimiento.DayNumber : 0));
    }

    [HttpGet("procesos/ejecuciones")]
    public async Task<List<EjecucionProceso>> Ejecuciones(CancellationToken ct) =>
        // Por Id y no por fecha: SQLite no sabe ordenar DateTimeOffset en la consulta.
        await db.Ejecuciones.AsNoTracking().OrderByDescending(e => e.Id).Take(20).ToListAsync(ct);

    [HttpPost("procesos/intereses")]
    public async Task<IActionResult> CorrerIntereses([FromServices] ICalculadoraIntereses calculadora, CancellationToken ct) =>
        Ok(new { cuentas = await calculadora.AplicarInteresesDelDiaAsync(ct) });

    [HttpPost("procesos/prestamos-vencidos")]
    public IActionResult EncolarPrestamosVencidos([FromServices] IBackgroundJobClient hangfire)
    {
        // Encolar devuelve enseguida; el trabajo corre en el servidor de Hangfire (otro hilo, u otro proceso).
        var id = hangfire.Enqueue<PrestamosVencidosJob>(job => job.EjecutarAsync(CancellationToken.None));
        return Accepted(new { trabajoId = id, dashboard = $"/hangfire/jobs/details/{id}" });
    }
}

public record PrestamoDto(int Id, string Numero, string Cliente, decimal SaldoPendiente, DateOnly FechaVencimiento,
    EstadoPrestamo Estado, int DiasAtraso);
