namespace Banca.Domain.Cuentas;

public enum EstadoCuenta
{
    Activa,
    Bloqueada
}

public enum TipoMovimiento
{
    Deposito,
    Retiro,
    TransferenciaEnviada,
    TransferenciaRecibida
}
