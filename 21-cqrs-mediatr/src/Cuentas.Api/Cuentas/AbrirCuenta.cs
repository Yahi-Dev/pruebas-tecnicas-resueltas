// PARA USAR ESTE ARCHIVO
// Qué hace: el caso de uso "abrir cuenta" completo en un archivo: el Command (los datos que llegan), su validador
//           (el formato; corre en ValidationBehavior antes del handler) y el handler (la lógica y el SaveChanges).
// Dónde va: Cuentas/ (una carpeta por módulo y un archivo por caso de uso: "vertical slice").
// Depende de: AppDbContext. MediatR encuentra el handler y FluentValidation el validador solos, por el assembly.

using System.Globalization;
using Cuentas.Api.Comun;
using Cuentas.Api.Datos;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Cuentas.Api.Cuentas;

public sealed record AbrirCuentaCommand(string Titular, TipoCuenta Tipo, decimal DepositoInicial) : ICommand<CuentaDto>;

public class AbrirCuentaValidator : AbstractValidator<AbrirCuentaCommand>
{
    // CAMBIA AQUÍ: el depósito mínimo para abrir una cuenta corriente.
    public const decimal MinimoCorriente = 1_000m;

    public AbrirCuentaValidator()
    {
        RuleFor(x => x.Titular).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Tipo).IsInEnum();   // "tipo": 5 en el JSON llega como un TipoCuenta que no existe
        RuleFor(x => x.DepositoInicial)
            .GreaterThanOrEqualTo(0m)
            .PrecisionScale(18, 2, ignoreTrailingZeros: true)   // 10.555 no: los montos van a centavos
            .WithMessage("El depósito inicial admite como máximo 2 decimales.");

        // Regla condicional: solo aplica a las cuentas corrientes.
        RuleFor(x => x.DepositoInicial)
            .GreaterThanOrEqualTo(MinimoCorriente)
            .When(x => x.Tipo == TipoCuenta.Corriente)
            .WithMessage(string.Create(CultureInfo.InvariantCulture, $"La cuenta corriente se abre con al menos {MinimoCorriente:N2}."));
    }
}

public class AbrirCuentaHandler(AppDbContext db) : IRequestHandler<AbrirCuentaCommand, CuentaDto>
{
    public async Task<CuentaDto> Handle(AbrirCuentaCommand comando, CancellationToken cancellationToken)
    {
        // PASO 1: el número es el último + 1.
        // OJO: dos aperturas al mismo tiempo sacarían el mismo número; el índice único hace fallar a la segunda.
        //      En SQL Server se usa una SEQUENCE (NEXT VALUE FOR) y el problema desaparece.
        var ultimo = await db.Cuentas.MaxAsync(c => (string?)c.Numero, cancellationToken);
        var numero = (ultimo is null ? 1_000_000_001L : long.Parse(ultimo, CultureInfo.InvariantCulture) + 1).ToString(CultureInfo.InvariantCulture);

        var cuenta = new Cuenta
        {
            Numero = numero,
            Titular = comando.Titular.Trim(),
            Tipo = comando.Tipo,
            Saldo = comando.DepositoInicial,
            FechaApertura = DateTime.Now
        };

        // PASO 2: el depósito de apertura queda como movimiento: el saldo siempre se puede explicar con los movimientos.
        if (comando.DepositoInicial > 0)
        {
            cuenta.Movimientos.Add(new Movimiento
            {
                Tipo = TipoMovimiento.Deposito,
                Monto = comando.DepositoInicial,
                SaldoDespues = comando.DepositoInicial,
                Descripcion = "Depósito de apertura",
                Fecha = cuenta.FechaApertura
            });
        }

        // PASO 3: un solo SaveChanges guarda la cuenta y su movimiento en la misma transacción.
        db.Cuentas.Add(cuenta);
        await db.SaveChangesAsync(cancellationToken);
        return CuentaDto.Desde(cuenta);
    }
}
