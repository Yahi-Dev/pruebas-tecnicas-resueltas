// PARA USAR ESTE ARCHIVO
// Qué hace: levanta la API completa en memoria con SQLite en memoria (con las cuentas de ejemplo que siembra
//           Program.cs) y suma un manejador de prueba para ver qué domain events salieron.
// Depende de: "public partial class Program" al final de Program.cs y el paquete Microsoft.AspNetCore.Mvc.Testing.

using Banca.Api.Datos;
using Banca.Api.Eventos;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Banca.Tests.Api;

public class ApiFactory : WebApplicationFactory<Program>
{
    private readonly SqliteConnection _conexion = new("DataSource=:memory:");

    public CapturaDeEventos Captura { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        _conexion.Open();
        builder.UseSetting("Logging:LogLevel:Default", "Warning");

        builder.ConfigureServices(services =>
        {
            // SIN ESTO NO FUNCIONA: hay que quitar el DbContextOptions de Program.cs; si no, se usa banca-ddd.db.
            services.Remove(services.Single(d => d.ServiceType == typeof(DbContextOptions<BancaDbContext>)));
            services.AddDbContext<BancaDbContext>(opciones => opciones.UseSqlite(_conexion));

            services.AddSingleton<IManejadorDeEvento>(Captura);
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
            _conexion.Dispose();
    }
}
