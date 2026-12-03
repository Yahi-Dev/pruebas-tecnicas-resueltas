// PARA USAR ESTE ARCHIVO
// Qué hace: las tablas que tocan los procesos: cuentas de ahorro (intereses diarios), intereses aplicados (para no
//           pagarlos dos veces), préstamos (marcar vencidos) y el registro de cada ejecución de un proceso.
// Dónde va: Datos/
// Depende de: nada.

namespace Procesos.Api.Datos;

public class CuentaAhorro
{
    public int Id { get; set; }
    public string Numero { get; set; } = "";
    public string Titular { get; set; } = "";
    public decimal Saldo { get; set; }
    public decimal TasaAnual { get; set; }   // en porcentaje: 2.5 = 2.5 % anual
    public bool Activa { get; set; } = true;
}

// Un registro por cuenta y por día. El índice único (CuentaId, Fecha) es lo que impide pagar dos veces el mismo día
// aunque el proceso corra varias veces o en dos servidores a la vez.
public class InteresAplicado
{
    public long Id { get; set; }
    public int CuentaId { get; set; }
    public DateOnly Fecha { get; set; }
    public decimal Monto { get; set; }
}

public enum EstadoPrestamo { Vigente, Vencido, Pagado }

public class Prestamo
{
    public int Id { get; set; }
    public string Numero { get; set; } = "";
    public string Cliente { get; set; } = "";
    public decimal SaldoPendiente { get; set; }
    public DateOnly FechaVencimiento { get; set; }
    public EstadoPrestamo Estado { get; set; } = EstadoPrestamo.Vigente;
}

// Bitácora de los procesos: cuándo corrieron, cuánto procesaron y, si fallaron, por qué.
public class EjecucionProceso
{
    public long Id { get; set; }
    public string Proceso { get; set; } = "";
    public DateTimeOffset Inicio { get; set; }
    public DateTimeOffset Fin { get; set; }
    public bool Exitosa { get; set; }
    public int Procesados { get; set; }
    public string? Error { get; set; }
}
