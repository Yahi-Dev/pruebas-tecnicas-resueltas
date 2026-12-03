namespace Reportes.Api.Cuentas;

public enum TipoMovimiento
{
    Debito,
    Credito
}

// Un débito o crédito de una cuenta. El monto siempre es positivo: el Tipo dice si suma o resta.
public class Movimiento
{
    public int Id { get; init; }

    public int CuentaId { get; init; }

    public DateTime FechaUtc { get; init; }

    public string Descripcion { get; init; } = "";

    public string Referencia { get; init; } = "";

    public TipoMovimiento Tipo { get; init; }

    public decimal Monto { get; init; }

    // Lo que le hace al saldo: + crédito, - débito.
    public decimal Efecto => Tipo == TipoMovimiento.Credito ? Monto : -Monto;
}
