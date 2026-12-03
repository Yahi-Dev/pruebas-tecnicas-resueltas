// PARA USAR ESTE ARCHIVO
// Qué hace: guarda en caché lo que trae la API externa (CacheMinutos) y convierte montos entre monedas.
// Dónde va: Tasas/
// Depende de: ITasaCambioClient, IMemoryCache (services.AddMemoryCache()) y TasasApiOptions.
// Registrar: services.AddScoped<ITasaCambioService, TasaCambioService>(); -> ya está en ApiExterna/RegistroTasasCambio.cs.

using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using TasasCambio.Api.ApiExterna;

namespace TasasCambio.Api.Tasas;

public sealed class TasaCambioService : ITasaCambioService
{
    private readonly ITasaCambioClient _cliente;
    private readonly IMemoryCache _cache;
    private readonly TasasApiOptions _opciones;

    public TasaCambioService(ITasaCambioClient cliente, IMemoryCache cache, IOptions<TasasApiOptions> opciones)
    {
        _cliente = cliente;
        _cache = cache;
        _opciones = opciones.Value;
    }

    public async Task<TasasDto?> ObtenerTasasAsync(string monedaBase, CancellationToken ct = default)
    {
        var moneda = monedaBase.Trim().ToUpperInvariant();
        // CAMBIA AQUÍ: la clave tiene que incluir TODO lo que cambia la respuesta (aquí solo la moneda base).
        var clave = $"tasas:{moneda}";

        // PASO 1: si ya está en caché, no se llama a la API externa.
        if (_cache.TryGetValue(clave, out TasasDto? enCache))
            return enCache;

        // PASO 2: llamar. Si falla lanza ApiExternaException y NO se guarda nada: la próxima petición vuelve a intentar.
        var tasas = await _cliente.ObtenerTasasAsync(moneda, ct);
        if (tasas is null)
            return null;

        // PASO 3: guardar con expiración absoluta desde appsettings.json (TasasApi:CacheMinutos).
        _cache.Set(clave, tasas, TimeSpan.FromMinutes(_opciones.CacheMinutos));
        return tasas;
    }

    public async Task<ConversionDto?> ConvertirAsync(decimal monto, string de, string a, CancellationToken ct = default)
    {
        // Usa las tasas de la moneda de origen (salen de la caché si ya se pidieron).
        var tasas = await ObtenerTasasAsync(de, ct);
        var destino = a.Trim().ToUpperInvariant();

        if (tasas is null || !tasas.Tasas.TryGetValue(destino, out var tasa))
            return null;

        // OJO: dinero en decimal (nunca double) y redondeo explícito a 2 decimales; AwayFromZero = 0.005 sube.
        var resultado = Math.Round(monto * tasa, 2, MidpointRounding.AwayFromZero);
        return new ConversionDto(monto, tasas.MonedaBase, destino, tasa, resultado, tasas.ActualizadoUtc);
    }
}
