// PARA USAR ESTE ARCHIVO
// Qué hace: entidades del dominio (Cliente 1-N Cuenta 1-N Transaccion) y el registro de auditoría.
// Dónde va: Models/
// Depende de: nada.
// Registrar: un DbSet por entidad en Data/AppDbContext.cs

namespace CuentasApi.Models;

public class Cliente
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public List<Cuenta> Cuentas { get; set; } = new();
}

public class Cuenta
{
    public int Id { get; set; }
    public string Numero { get; set; } = string.Empty;
    // OJO: dinero siempre decimal (con HasPrecision(18, 2) en AppDbContext). Las entidades no cambiaron entre antes y despues.
    public decimal Saldo { get; set; }
    public int ClienteId { get; set; }
    // OJO: la navegación queda null si no haces Include o Select; por eso los null checks y las proyecciones del controlador.
    public Cliente Cliente { get; set; } = null!;
    public List<Transaccion> Transacciones { get; set; } = new();
}

public class Transaccion
{
    public int Id { get; set; }
    public int CuentaId { get; set; }
    public Cuenta Cuenta { get; set; } = null!;
    // CAMBIA AQUÍ: "Deposito" o "Retiro"; si prefieres, cámbialo por un enum.
    public string Tipo { get; set; } = string.Empty;
    public decimal Monto { get; set; }
    public DateTime Fecha { get; set; }
}

public class Auditoria
{
    public int Id { get; set; }
    public string Accion { get; set; } = string.Empty;
    public DateTime Fecha { get; set; }
}
