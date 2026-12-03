// PARA USAR ESTE ARCHIVO
// Qué hace: la Query del detalle de una cuenta con sus últimos movimientos. Lado de lectura: no cambia nada y
//           proyecta directo al DTO en una sola consulta.
// Dónde va: Cuentas/

using Cuentas.Api.Comun;
using Cuentas.Api.Datos;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Cuentas.Api.Cuentas;

public sealed record ObtenerCuentaQuery(int Id) : IQuery<CuentaDetalleDto>;

public class ObtenerCuentaHandler(AppDbContext db) : IRequestHandler<ObtenerCuentaQuery, CuentaDetalleDto>
{
    // CAMBIA AQUÍ: cuántos movimientos trae el detalle.
    private const int CantidadMovimientos = 10;

    public async Task<CuentaDetalleDto> Handle(ObtenerCuentaQuery consulta, CancellationToken cancellationToken)
    {
        // Select directo al DTO: EF trae solo esas columnas y no rastrea entidades (no hace falta AsNoTracking).
        // OJO: los movimientos se ordenan por Id (el orden en que se guardaron), del más reciente al más viejo.
        return await db.Cuentas
            .Where(c => c.Id == consulta.Id)
            .Select(c => new CuentaDetalleDto(
                c.Id,
                c.Numero,
                c.Titular,
                c.Tipo,
                c.Saldo,
                c.FechaApertura,
                c.Movimientos
                    .OrderByDescending(m => m.Id)
                    .Take(CantidadMovimientos)
                    .Select(m => new MovimientoDto(m.Fecha, m.Tipo, m.Monto, m.SaldoDespues, m.Descripcion))
                    .ToList()))
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new NoEncontradoException($"No existe la cuenta {consulta.Id}.");
    }
}
