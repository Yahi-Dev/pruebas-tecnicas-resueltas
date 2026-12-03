// PARA USAR ESTE ARCHIVO
// Qué hace: un movimiento de la cuenta. Es una entidad (tiene Id) que vive DENTRO del agregado: solo la crea Cuenta
//           (constructor internal) y nunca cambia.
// Dónde va: Domain/Cuentas/
// OJO: no tiene CuentaId. Para el dominio un movimiento es parte de su cuenta; la llave foránea es un detalle de la
//      base que EF Core maneja como shadow property (Api/Datos/Configuraciones.cs).

using Banca.Domain.Comun;

namespace Banca.Domain.Cuentas;

public sealed class Movimiento
{
    // Para EF Core, que lo crea vacío al leer de la base.
    private Movimiento()
    {
    }

    internal Movimiento(TipoMovimiento tipo, Dinero monto, Dinero saldoDespues, DateTime fecha, string concepto)
    {
        Tipo = tipo;
        Monto = monto;
        SaldoDespues = saldoDespues;
        Fecha = fecha;
        Concepto = concepto;
    }

    public long Id { get; private set; }
    public TipoMovimiento Tipo { get; private set; }
    public Dinero Monto { get; private set; } = null!;
    public Dinero SaldoDespues { get; private set; } = null!;
    public DateTime Fecha { get; private set; }
    public string Concepto { get; private set; } = string.Empty;
}
