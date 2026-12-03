namespace Pagos.Models;

public class PagoRequest
{
    public int ClienteId { get; set; }
    public int PrestamoId { get; set; }
    public string NumeroTarjeta { get; set; } = string.Empty;
    public string Cvv { get; set; } = string.Empty;
    public string Vencimiento { get; set; } = string.Empty;
    public string TipoTarjeta { get; set; } = string.Empty;
    public double Monto { get; set; }
}
