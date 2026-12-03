using System.Net.Http.Headers;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Pagos.Corregido.Application;
using Pagos.Corregido.Infrastructure;

namespace Pagos.Corregido;

// PARA USAR ESTE ARCHIVO
// Qué hace: registra todo el módulo de pagos en DI con una sola línea.
// Dónde va: raíz del proyecto de pagos (o Infrastructure/DependencyInjection.cs).
// Depende de: todas las clases del módulo y de esta configuración (ApiKey y cadena con clave van en user-secrets):
//   "ConnectionStrings": { "Pagos": "Server=(localdb)\\MSSQLLocalDB;Database=Pagos;Trusted_Connection=True;TrustServerCertificate=True" },
//   "Pasarela": { "UrlBase": "https://api.pasarela.example.com/", "ApiKey": "(user-secrets)", "TimeoutSegundos": 15 },
//   "Correo": { "Servidor": "smtp.banco.local", "Puerto": 587, "Remitente": "notificaciones@banco.local" }
// Registrar: builder.Services.AddPagos(builder.Configuration); en Program.cs
public static class PagosServiceCollectionExtensions
{
    public static IServiceCollection AddPagos(this IServiceCollection services, IConfiguration configuration)
    {
        // PASO 1: opciones desde configuración (nada de secretos en el código).
        services.Configure<PasarelaOptions>(configuration.GetSection(PasarelaOptions.Seccion));
        services.Configure<CorreoOptions>(configuration.GetSection(CorreoOptions.Seccion));

        // PASO 2: HttpClient tipado. IHttpClientFactory reutiliza conexiones (adiós al new HttpClient() por llamada).
        // OJO: si le agregas reintentos (Polly) a este POST, que sea solo porque ya manda Idempotency-Key; sin eso, cobra dos veces.
        services.AddHttpClient<IPasarelaPagos, PasarelaPagosHttp>((sp, http) =>
        {
            var opciones = sp.GetRequiredService<IOptions<PasarelaOptions>>().Value;
            http.BaseAddress = new Uri(opciones.UrlBase);
            http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", opciones.ApiKey);
            http.Timeout = TimeSpan.FromSeconds(opciones.TimeoutSegundos);
        });

        // PASO 3: una comisión por marca. Marca nueva = clase nueva + una línea aquí.
        services.AddSingleton<IComisionTarjeta, ComisionVisa>();
        services.AddSingleton<IComisionTarjeta, ComisionMastercard>();
        services.AddSingleton<IComisionTarjeta, ComisionAmex>();
        services.AddSingleton<CalculadoraComision>();

        // PASO 4: reloj (UTC y testeable), repositorio, correo y el servicio.
        // SIN ESTO NO FUNCIONA: sin TimeProvider registrado sale "Unable to resolve service for type 'System.TimeProvider'".
        services.AddSingleton(TimeProvider.System);
        services.AddScoped<IPagoRepository, PagoRepository>();
        services.AddScoped<INotificador, NotificadorCorreo>();
        services.AddScoped<IPagoService, PagoService>();

        return services;
    }
}
