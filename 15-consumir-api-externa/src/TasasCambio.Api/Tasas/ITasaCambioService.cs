namespace TasasCambio.Api.Tasas;

// null = la moneda no existe (el controller responde 404). Las fallas de la API externa llegan como ApiExternaException.
public interface ITasaCambioService
{
    Task<TasasDto?> ObtenerTasasAsync(string monedaBase, CancellationToken ct = default);

    Task<ConversionDto?> ConvertirAsync(decimal monto, string de, string a, CancellationToken ct = default);
}
