// PARA USAR ESTE ARCHIVO
// Qué hace: GET api/cuentas y GET api/cuentas/{id} para ver saldos y últimos movimientos.
// Dónde va: Controllers/
// Depende de: AppDbContext, CuentaDto, CuentaDetalleDto, MovimientoDto.
// OJO: son lecturas simples, por eso consulta el DbContext directo (AsNoTracking). La lógica de negocio va en servicios.

using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Transferencias.Api.Application.Cuentas;
using Transferencias.Api.Infrastructure;

namespace Transferencias.Api.Controllers;

[ApiController]
[Route("api/cuentas")]
public class CuentasController : ControllerBase
{
    private readonly AppDbContext _db;

    public CuentasController(AppDbContext db) => _db = db;

    [HttpGet]
    public async Task<ActionResult<List<CuentaDto>>> Listar(CancellationToken ct) =>
        await _db.Cuentas.AsNoTracking()
            .OrderBy(c => c.Id)
            .Select(c => new CuentaDto(c.Id, c.Numero, c.Titular, c.Saldo))
            .ToListAsync(ct);

    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(CuentaDetalleDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CuentaDetalleDto>> Obtener(int id, CancellationToken ct)
    {
        var cuenta = await _db.Cuentas.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id, ct);
        if (cuenta is null)
            return Problem(detail: $"La cuenta {id} no existe.", statusCode: StatusCodes.Status404NotFound);

        // OJO: se ordena por Id y no por Monto: SQLite no sabe ordenar columnas decimal (las guarda como texto).
        var movimientos = await _db.Movimientos.AsNoTracking()
            .Where(m => m.CuentaId == id)
            .OrderByDescending(m => m.Id)
            .Take(20)
            .Select(m => new MovimientoDto(m.Id, m.Tipo.ToString(), m.Monto, m.Fecha, m.Referencia, m.Descripcion))
            .ToListAsync(ct);

        return new CuentaDetalleDto(cuenta.Id, cuenta.Numero, cuenta.Titular, cuenta.Saldo, movimientos);
    }
}
