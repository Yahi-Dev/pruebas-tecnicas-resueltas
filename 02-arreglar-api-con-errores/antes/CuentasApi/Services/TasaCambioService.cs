// PARA USAR ESTE ARCHIVO
// Qué hace: consulta la tasa del dólar (pesos por 1 USD) a un servicio externo por HTTP.
// Dónde va: Services/
// Depende de: IConfiguration (sección TasaCambio de appsettings.json), TasaDto.
// Registrar: builder.Services.AddScoped<ITasaCambioService, TasaCambioService>(); en Program.cs

using CuentasApi.Dtos;

namespace CuentasApi.Services;

public interface ITasaCambioService
{
    Task<decimal> ObtenerTasaUsdAsync();
}

public class TasaCambioService : ITasaCambioService
{
    private readonly string? _urlBase;

    public TasaCambioService(IConfiguration configuration)
    {
        _urlBase = configuration["TasaCambio:Url"];
    }

    public async Task<decimal> ObtenerTasaUsdAsync()
    {
        try
        {
            using var http = new HttpClient();
            var tasa = await http.GetFromJsonAsync<TasaDto>(_urlBase + "api/tasas-falsas/usd");
            return tasa!.Tasa;
        }
        catch
        {
        }

        return 0;
    }
}
