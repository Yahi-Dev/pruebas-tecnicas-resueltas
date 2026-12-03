using TasasCambio.Api.Tasas;

namespace TasasCambio.Api.ApiExterna;

// Contrato del cliente tipado. Devuelve null si la API externa no reconoce la moneda; si falla, lanza ApiExternaException.
public interface ITasaCambioClient
{
    Task<TasasDto?> ObtenerTasasAsync(string monedaBase, CancellationToken ct = default);
}
