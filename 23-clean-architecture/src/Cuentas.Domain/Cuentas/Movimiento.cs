// PARA USAR ESTE ARCHIVO
// Qué hace: un depósito o un retiro, con el saldo que dejó. Solo lo crea Cuenta (constructor internal): no puede
//           existir un movimiento que no haya cambiado el saldo de verdad.
// Dónde va: Cuentas.Domain/Cuentas/

namespace Cuentas.Domain.Cuentas;

public class Movimiento
{
    // Para EF Core, que lo crea vacío al leer de la base.
    private Movimiento()
    {
    }

    internal Movimiento(TipoMovimiento tipo, decimal monto, decimal saldoDespues, DateTime fecha, string? descripcion)
    {
        Tipo = tipo;
        Monto = monto;
        SaldoDespues = saldoDespues;
        Fecha = fecha;
        Descripcion = descripcion;
    }

    public long Id { get; private set; }
    public int CuentaId { get; private set; }
    public TipoMovimiento Tipo { get; private set; }
    public decimal Monto { get; private set; }
    public decimal SaldoDespues { get; private set; }
    public DateTime Fecha { get; private set; }
    public string? Descripcion { get; private set; }
}
