namespace Banca.Domain.Comun;

// Un hecho del negocio que ya pasó. Se nombra en pasado: CuentaAbierta, TransferenciaRealizada.
public interface IEventoDeDominio
{
    DateTime OcurrioEl { get; }
}
