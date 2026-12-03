namespace Reportes.Api.Cuentas;

// Cuenta bancaria. Con EF Core sería una entidad más (SaldoApertura con HasPrecision(18, 2)).
public class Cuenta
{
    public int Id { get; init; }

    public string Numero { get; init; } = "";

    public string Titular { get; init; } = "";

    public string Tipo { get; init; } = "";

    public string Moneda { get; init; } = "DOP";

    // Saldo antes del primer movimiento registrado. El saldo a cualquier fecha = esto + los movimientos anteriores.
    public decimal SaldoApertura { get; init; }
}
