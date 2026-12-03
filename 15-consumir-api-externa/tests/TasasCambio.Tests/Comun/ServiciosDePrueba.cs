// PARA USAR ESTE ARCHIVO
// Qué hace: arma un contenedor de DI con el MISMO registro que Program.cs (AddTasasDeCambio) pero con el handler falso.
//           Así los tests unitarios prueban el cliente con Polly y la caché reales, sin red.
// Dónde va: tests/TasasCambio.Tests/Comun/
// Depende de: ApiExterna/RegistroTasasCambio.cs y HandlerFalso.

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using TasasCambio.Api.ApiExterna;

namespace TasasCambio.Tests.Comun;

public static class ServiciosDePrueba
{
    public static ServiceProvider Crear(HandlerFalso handler, int reintentos = 3, int timeoutPorIntentoSegundos = 3)
    {
        // CAMBIA AQUÍ: la sección de appsettings.json de tu API. EsperaReintentoMs = 0 para que los tests vuelen.
        var configuracion = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["TasasApi:UsarApiFalsa"] = "true",
                ["TasasApi:BaseUrl"] = "https://open.er-api.com/v6/",
                ["TasasApi:BaseUrlFalsa"] = "http://localhost:5151/v6/",
                ["TasasApi:TimeoutSegundos"] = "10",
                ["TasasApi:TimeoutPorIntentoSegundos"] = timeoutPorIntentoSegundos.ToString(),
                ["TasasApi:Reintentos"] = reintentos.ToString(),
                ["TasasApi:EsperaReintentoMs"] = "0",
                ["TasasApi:CacheMinutos"] = "5"
            })
            .Build();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddTasasDeCambio(configuracion);

        // SIN ESTO NO FUNCIONA: sin reemplazar el handler primario, el test sale a la red de verdad.
        // El nombre del cliente tipado es el nombre de la interfaz: "ITasaCambioClient".
        services.AddHttpClient(nameof(ITasaCambioClient)).ConfigurePrimaryHttpMessageHandler(() => handler);

        return services.BuildServiceProvider();
    }
}
