// PARA USAR ESTE ARCHIVO
// Qué hace: el caso de uso "depositar": Command, validador y handler. Suma al saldo y registra el movimiento.
// Dónde va: Cuentas/
// VA CONECTADO CON: Retirar.cs (el mismo esquema, con la regla del saldo).

using Cuentas.Api.Comun;
using Cuentas.Api.Datos;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Cuentas.Api.Cuentas;

public sealed record DepositarCommand(int CuentaId, decimal Monto, string? Descripcion) : ICommand<CuentaDto>;

public class DepositarValidator : AbstractValidator<DepositarCommand>
{
    public DepositarValidator()
    {
        RuleFor(x => x.CuentaId).GreaterThan(0);
        RuleFor(x => x.Monto)
            .GreaterThan(0m)
            .PrecisionScale(18, 2, ignoreTrailingZeros: true).WithMessage("El monto admite como máximo 2 decimales.");
        RuleFor(x => x.Descripcion).MaximumLength(200);
    }
}

public class DepositarHandler(AppDbContext db) : IRequestHandler<DepositarCommand, CuentaDto>
{
    public async Task<CuentaDto> Handle(DepositarCommand comando, CancellationToken cancellationToken)
    {
        // PASO 1: que exista. "No existe" no es un error de formato: lo sabe la base, por eso va aquí (404).
        var cuenta = await db.Cuentas.FirstOrDefaultAsync(c => c.Id == comando.CuentaId, cancellationToken)
            ?? throw new NoEncontradoException($"No existe la cuenta {comando.CuentaId}.");

        // PASO 2: cambiar el saldo y dejar el movimiento con el saldo resultante.
        cuenta.Saldo += comando.Monto;
        db.Movimientos.Add(new Movimiento
        {
            CuentaId = cuenta.Id,
            Tipo = TipoMovimiento.Deposito,
            Monto = comando.Monto,
            SaldoDespues = cuenta.Saldo,
            Descripcion = comando.Descripcion,
            Fecha = DateTime.Now
        });

        await db.SaveChangesAsync(cancellationToken);
        return CuentaDto.Desde(cuenta);
    }
}
