// PARA USAR ESTE ARCHIVO
// Qué hace: un renglón del estado de cuenta. Cada transferencia crea 2: Debito en el origen y Credito en el destino.
// Dónde va: Domain/
// Depende de: Cuenta (por CuentaId).
// VA CONECTADO CON: Infrastructure/AppDbContext.cs (DbSet<Movimiento>, FK a Cuenta y enum guardado como texto).

namespace Transferencias.Api.Domain;

public enum TipoMovimiento
{
    Debito = 1,
    Credito = 2
}

public class Movimiento
{
    public int Id { get; set; }

    public int CuentaId { get; set; }

    public TipoMovimiento Tipo { get; set; }

    public decimal Monto { get; set; }

    // OJO: guarda siempre DateTime.UtcNow; la hora local se calcula al mostrar.
    public DateTime Fecha { get; set; }

    // La misma Referencia en el débito y en el crédito: une las dos patas de la transferencia (es el número del comprobante).
    public Guid Referencia { get; set; }

    public string? Descripcion { get; set; }
}
