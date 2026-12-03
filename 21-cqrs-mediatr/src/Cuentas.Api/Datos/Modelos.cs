// PARA USAR ESTE ARCHIVO
// Qué hace: las entidades de la base: la cuenta y sus movimientos (depósitos y retiros).
// Dónde va: Datos/
// VA CONECTADO CON: AppDbContext.cs (configuración y datos de ejemplo).

namespace Cuentas.Api.Datos;

public enum TipoCuenta
{
    Ahorro,
    Corriente
}

public enum TipoMovimiento
{
    Deposito,
    Retiro
}

public class Cuenta
{
    public int Id { get; set; }
    public string Numero { get; set; } = string.Empty;
    public string Titular { get; set; } = string.Empty;
    public TipoCuenta Tipo { get; set; }
    public decimal Saldo { get; set; }
    public DateTime FechaApertura { get; set; }
    public List<Movimiento> Movimientos { get; set; } = [];
}

public class Movimiento
{
    public long Id { get; set; }
    public int CuentaId { get; set; }
    public TipoMovimiento Tipo { get; set; }
    public decimal Monto { get; set; }
    public decimal SaldoDespues { get; set; }
    public string? Descripcion { get; set; }
    public DateTime Fecha { get; set; }
}
