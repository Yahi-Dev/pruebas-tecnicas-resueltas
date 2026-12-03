namespace Reportes.Api.Cuentas;

// Las tres consultas que necesita un estado de cuenta. Hoy las resuelve CuentasEnMemoria; con una base, una clase con
// EF Core o Dapper que implemente esta misma interfaz (ver el comentario de CuentasEnMemoria).
public interface ICuentasRepositorio
{
    IReadOnlyList<Cuenta> ListarCuentas();

    Cuenta? BuscarCuenta(int id);

    // Saldo de la cuenta justo antes de esa fecha (saldo de apertura + movimientos anteriores).
    decimal SaldoAntesDe(int cuentaId, DateTime fechaUtc);

    // Movimientos con desdeUtc <= FechaUtc < hastaUtc, ordenados por fecha.
    IReadOnlyList<Movimiento> Movimientos(int cuentaId, DateTime desdeUtc, DateTime hastaUtc);
}
