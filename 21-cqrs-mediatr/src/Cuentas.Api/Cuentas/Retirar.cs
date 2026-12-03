// PARA USAR ESTE ARCHIVO
// Qué hace: el caso de uso "retirar": Command, validador y handler. Si el saldo no alcanza lanza
//           ReglaDeNegocioException (422) y no cambia nada.
// Dónde va: Cuentas/

using System.Globalization;
using Cuentas.Api.Comun;
using Cuentas.Api.Datos;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Cuentas.Api.Cuentas;

public sealed record RetirarCommand(int CuentaId, decimal Monto, string? Descripcion) : ICommand<CuentaDto>;

public class RetirarValidator : AbstractValidator<RetirarCommand>
{
    public RetirarValidator()
    {
        RuleFor(x => x.CuentaId).GreaterThan(0);
        RuleFor(x => x.Monto)
            .GreaterThan(0m)
            .PrecisionScale(18, 2, ignoreTrailingZeros: true).WithMessage("El monto admite como máximo 2 decimales.");
        RuleFor(x => x.Descripcion).MaximumLength(200);
    }
}

public class RetirarHandler(AppDbContext db) : IRequestHandler<RetirarCommand, CuentaDto>
{
    public async Task<CuentaDto> Handle(RetirarCommand comando, CancellationToken cancellationToken)
    {
        var cuenta = await db.Cuentas.FirstOrDefaultAsync(c => c.Id == comando.CuentaId, cancellationToken)
            ?? throw new NoEncontradoException($"No existe la cuenta {comando.CuentaId}.");

        // PASO 1: la regla del saldo depende del estado ACTUAL de la cuenta, por eso va en el handler y no en el
        // validador (el validador solo mira los datos que llegaron).
        // OJO: dos retiros al mismo tiempo pueden leer el mismo saldo. En SQL Server: [Timestamp] (rowversion) en la
        //      entidad, o un UPDATE ... WHERE Saldo >= @Monto (ver los proyectos 08 y 14).
        if (comando.Monto > cuenta.Saldo)
            throw new ReglaDeNegocioException(string.Create(CultureInfo.InvariantCulture,
                $"Saldo insuficiente en la cuenta {cuenta.Numero}. Disponible: {cuenta.Saldo:N2}, solicitado: {comando.Monto:N2}."));

        // PASO 2: restar y dejar el movimiento.
        cuenta.Saldo -= comando.Monto;
        db.Movimientos.Add(new Movimiento
        {
            CuentaId = cuenta.Id,
            Tipo = TipoMovimiento.Retiro,
            Monto = comando.Monto,
            SaldoDespues = cuenta.Saldo,
            Descripcion = comando.Descripcion,
            Fecha = DateTime.Now
        });

        await db.SaveChangesAsync(cancellationToken);
        return CuentaDto.Desde(cuenta);
    }
}
