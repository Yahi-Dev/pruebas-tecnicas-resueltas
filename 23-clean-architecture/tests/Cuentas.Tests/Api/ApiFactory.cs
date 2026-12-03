// PARA USAR ESTE ARCHIVO
// Qué hace: levanta la API completa en memoria (las cuatro capas de verdad), cambiando solo la base por SQLite en
//           memoria. Las migraciones y las cuentas de ejemplo las pone Program.cs al arrancar, igual que en producción.
// Depende de: "public partial class Program" al final de Program.cs y el paquete Microsoft.AspNetCore.Mvc.Testing.

using Cuentas.Infrastructure.Datos;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Cuentas.Tests.Api;

public class ApiFactory : WebApplicationFactory<Program>
{
    private readonly SqliteConnection _conexion = new("DataSource=:memory:");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        _conexion.Open();
        builder.UseSetting("Logging:LogLevel:Default", "Warning");

        builder.ConfigureServices(services =>
        {
            // SIN ESTO NO FUNCIONA: hay que quitar el DbContextOptions que registró AddInfrastructure; si no, los
            // tests usarían el archivo cuentas-clean.db.
            services.Remove(services.Single(d => d.ServiceType == typeof(DbContextOptions<AppDbContext>)));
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
