namespace Pagos.Models;

public class PagoDto
{
    public string TransaccionId { get; set; } = string.Empty;
    public int PrestamoId { get; set; }
    public string DescripcionPrestamo { get; set; } = string.Empty;
    public double Monto { get; set; }
    public DateTime Fecha { get; set; }
}
