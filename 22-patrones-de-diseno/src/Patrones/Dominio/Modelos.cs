// PARA USAR ESTE ARCHIVO
// Qué hace: las dos entidades que usan todos los ejemplos: la cuenta y la transacción (transferencia).
// Dónde va: Dominio/

namespace Patrones.Dominio;

public enum TipoCuenta
{
    Ahorro,
    Corriente,
    Nomina
}

public class Cuenta
{
    public int Id { get; set; }
    public string Numero { get; set; } = string.Empty;
    public string Titular { get; set; } = string.Empty;
    public string Cedula { get; set; } = string.Empty;
    public TipoCuenta Tipo { get; set; }
    public decimal Saldo { get; set; }
    public bool Activa { get; set; } = true;
    public DateTime UltimoMovimiento { get; set; }
}

public class Transaccion
{
    public long Id { get; set; }
    public string Referencia { get; set; } = string.Empty;
    public int CuentaOrigenId { get; set; }
    public int CuentaDestinoId { get; set; }
    public decimal Monto { get; set; }
    public DateTime Fecha { get; set; }
}
