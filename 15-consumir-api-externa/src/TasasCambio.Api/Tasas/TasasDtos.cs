namespace TasasCambio.Api.Tasas;

// Lo que devuelve NUESTRA API (no el formato de la API externa). Dinero y tasas siempre en decimal, fechas en UTC.
public sealed record TasasDto(string MonedaBase, DateTime ActualizadoUtc, IReadOnlyDictionary<string, decimal> Tasas);

public sealed record ConversionDto(decimal Monto, string De, string A, decimal Tasa, decimal Resultado, DateTime TasaActualizadaUtc);
