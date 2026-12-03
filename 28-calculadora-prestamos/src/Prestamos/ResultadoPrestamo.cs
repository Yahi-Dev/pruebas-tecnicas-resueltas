namespace Prestamos;

// Una fila de la tabla de amortización. JSON: { numero, fechaPago, cuota, interes, capital, balance }.
// FechaPago es null si no se indicó la fecha de inicio (desembolso).
public sealed record CuotaAmortizacion(int Numero, DateOnly? FechaPago, decimal Cuota, decimal Interes, decimal Capital, decimal Balance);

// Resultado completo: cuota fija, tabla y totales. TotalPagado = monto + TotalIntereses.
public sealed record ResultadoPrestamo(
    decimal Monto,
    decimal TasaAnual,
    int PlazoMeses,
    decimal CuotaMensual,
    IReadOnlyList<CuotaAmortizacion> Tabla,
    decimal TotalIntereses,
    decimal TotalPagado);
