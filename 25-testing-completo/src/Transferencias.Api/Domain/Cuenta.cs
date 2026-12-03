// PARA USAR ESTE ARCHIVO
// Qué hace: entidad Cuenta con sus dos reglas propias: no se debita más que el saldo y los montos son positivos.
// Dónde va: Domain/
// VA CONECTADO CON: Infrastructure/AppDbContext.cs (DbSet<Cuenta>, precisión del saldo y número único).
// OJO: las entidades NO se mockean. En los tests se crean con new (o con CuentaBuilder) y se prueban directo
//      (tests/Transferencias.Tests/Unitarios/CuentaTests.cs).

namespace Transferencias.Api.Domain;

public class Cuenta
{
    public int Id { get; set; }
    public string NumeroCuenta { get; set; } = string.Empty;
    public string Titular { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public decimal Saldo { get; set; }

    public void Debitar(decimal monto)
    {
        ValidarMonto(monto);
        if (monto > Saldo)
            throw new InvalidOperationException($"Saldo insuficiente en la cuenta {NumeroCuenta}.");

        Saldo -= monto;
    }

    public void Acreditar(decimal monto)
    {
        ValidarMonto(monto);
        Saldo += monto;
    }

    private static void ValidarMonto(decimal monto)
    {
        if (monto <= 0)
            throw new ArgumentOutOfRangeException(nameof(monto), monto, "El monto debe ser mayor que cero.");
    }
}
