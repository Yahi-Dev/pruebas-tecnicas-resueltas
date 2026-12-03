// PARA USAR ESTE ARCHIVO
// Qué hace: la Query del listado: filtro opcional por titular y paginación. También tiene validador: las Queries
//           pasan por el mismo pipeline que los Commands.
// Dónde va: Cuentas/
// Uso: GET /api/cuentas?titular=ana&pagina=1&tamanoPagina=20

using Cuentas.Api.Comun;
using Cuentas.Api.Datos;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Cuentas.Api.Cuentas;

// Propiedades con valor por defecto (y no constructor) para que [FromQuery] las llene desde la URL.
public sealed record ListarCuentasQuery : IQuery<ResultadoPaginado<CuentaDto>>
{
    public string? Titular { get; init; }
    public int Pagina { get; init; } = 1;
    public int TamanoPagina { get; init; } = 20;
}

public class ListarCuentasValidator : AbstractValidator<ListarCuentasQuery>
{
    public ListarCuentasValidator()
    {
        RuleFor(x => x.Pagina).GreaterThanOrEqualTo(1);
        // CAMBIA AQUÍ: el máximo por página. Sin límite, alguien pide tamanoPagina=1000000 y carga toda la tabla.
        RuleFor(x => x.TamanoPagina).InclusiveBetween(1, 100);
        RuleFor(x => x.Titular).MaximumLength(100);
    }
}

public class ListarCuentasHandler(AppDbContext db) : IRequestHandler<ListarCuentasQuery, ResultadoPaginado<CuentaDto>>
{
    public async Task<ResultadoPaginado<CuentaDto>> Handle(ListarCuentasQuery consulta, CancellationToken cancellationToken)
    {
        // PASO 1: el filtro se arma sobre IQueryable: todavía no va a la base.
        var cuentas = db.Cuentas.AsQueryable();
        if (!string.IsNullOrWhiteSpace(consulta.Titular))
        {
            // EF.Functions.Like se traduce a LIKE, que no distingue mayúsculas (SQL Server con la collation por
            // defecto, y SQLite en letras sin tilde). Contains en SQLite sí las distingue.
            // OJO: si el texto trae % o _ funcionan como comodines.
            cuentas = cuentas.Where(c => EF.Functions.Like(c.Titular, $"%{consulta.Titular.Trim()}%"));
        }

        // PASO 2: dos consultas: el total (para el paginador de la pantalla) y la página pedida.
        var total = await cuentas.CountAsync(cancellationToken);
        var elementos = await cuentas
            .OrderBy(c => c.Numero)   // SIN ESTO NO FUNCIONA bien: Skip/Take sin OrderBy puede repetir o saltar filas
            .Skip((consulta.Pagina - 1) * consulta.TamanoPagina)
            .Take(consulta.TamanoPagina)
            .Select(c => new CuentaDto(c.Id, c.Numero, c.Titular, c.Tipo, c.Saldo))
            .ToListAsync(cancellationToken);

        return new ResultadoPaginado<CuentaDto>(elementos, total, consulta.Pagina, consulta.TamanoPagina);
    }
}
