// PARA USAR ESTE ARCHIVO
// Qué hace: levanta la API completa en memoria para los tests, con SQLite en memoria y las 12 cuentas semilla.
// Dónde va: proyecto de tests (paquete Microsoft.AspNetCore.Mvc.Testing 8.0.34).
// Depende de: Program (necesita "public partial class Program { }" al final de Program.cs) y AppDbContext.

using System.Text.Json;
using System.Text.Json.Serialization;
using Cuentas.Api.Infrastructure;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Cuentas.Api.Tests;

public class ApiFactory : WebApplicationFactory<Program>
{
    // Mismas opciones que la API: camelCase y enums como texto ("Ahorro").
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    // SIN ESTO NO FUNCIONA: la base en memoria vive solo mientras esta conexión siga abierta.
    private readonly SqliteConnection _conexion = new("DataSource=:memory:");

    // CAMBIA AQUÍ (en una clase hija): valores de appsettings.json que un test necesita distintos.
    protected virtual IReadOnlyDictionary<string, string> Ajustes { get; } = new Dictionary<string, string>();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        _conexion.Open();

        // "Testing" y no "Development" (el valor por defecto aquí): sin Swagger ni el SQL de EF en la consola.
        builder.UseEnvironment("Testing");
        builder.UseSetting("Serilog:MinimumLevel:Default", "Warning");
        foreach (var (clave, valor) in Ajustes)
            builder.UseSetting(clave, valor);

        builder.ConfigureTestServices(services =>
        {
            // SIN ESTO NO FUNCIONA: hay que quitar el DbContextOptions que registró AddBaseDeDatos; si no, usa cuentas.db.
            services.RemoveAll<DbContextOptions<AppDbContext>>();
            services.AddDbContext<AppDbContext>(opciones => opciones.UseSqlite(_conexion));
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
            _conexion.Dispose();
    }
}

// La misma API con otros valores de configuración (rate limit bajo, opciones inválidas...).
public sealed class ApiConAjustes(Dictionary<string, string> ajustes) : ApiFactory
{
    protected override IReadOnlyDictionary<string, string> Ajustes { get; } = ajustes;
}
