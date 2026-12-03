// Una transferencia hecha. FechaUtc la pone el servicio con el TimeProvider (nunca DateTime.Now).
namespace Transferencias.Api.Domain;

public class Transferencia
{
    public int Id { get; set; }
    public int CuentaOrigenId { get; set; }
    public int CuentaDestinoId { get; set; }
    public decimal Monto { get; set; }
    public string Concepto { get; set; } = string.Empty;
    public DateTime FechaUtc { get; set; }
}
