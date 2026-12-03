namespace Reportes.Api.EstadosCuenta;

// El estado de cuenta ya calculado. Excel, PDF y JSON se arman con este mismo objeto: el cálculo está en un solo lugar
// (EstadoCuentaService) y cada formato solo lo dibuja.
public record EstadoCuenta(
    string NumeroCuenta,
    string Titular,
    string TipoCuenta,
    string Moneda,
    DateOnly Desde,
    DateOnly Hasta,
    decimal SaldoInicial,
    IReadOnlyList<LineaEstadoCuenta> Movimientos,
    decimal TotalDebitos,
    decimal TotalCreditos,
    decimal SaldoFinal,
    DateTime GeneradoUtc);

// Una fila: el débito o el crédito (el otro va en 0) y el saldo corrido después del movimiento.
public record LineaEstadoCuenta(
    DateTime FechaUtc,
    string Descripcion,
    string Referencia,
    decimal Debito,
    decimal Credito,
    decimal Saldo);

// Para el <select> de la página.
public record CuentaResumen(int Id, string Numero, string Titular, string Moneda);
