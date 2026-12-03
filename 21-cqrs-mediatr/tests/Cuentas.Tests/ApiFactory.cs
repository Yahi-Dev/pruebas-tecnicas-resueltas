// PARA USAR ESTE ARCHIVO
// Qué hace: levanta la API completa en memoria para los tests de integración, cambiando la base por SQLite en memoria.
// Dónde va: tests/Cuentas.Tests/ (paquete Microsoft.AspNetCore.Mvc.Testing 8.0.34).
// Depende de: "public partial class Program { }" al final de Program.cs.
// Uso: public class MisTests : IClassFixture<ApiFactory>  y luego  factory.CreateClient().

using Cuentas.Api.Datos;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Cuentas.Tests;

public class ApiFactory : WebApplicationFactory<Program>
{
    private readonly SqliteConnection _conexion = new("DataSource=:memory:");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        _conexion.Open();
        builder.UseSetting("Logging:LogLevel:Default", "Warning");

        builder.ConfigureServices(services =>
        {
            // SIN ESTO NO FUNCIONA: hay que quitar el DbContextOptions que registró Program.cs; si no, los tests
            // usarían el archivo cuentas-cqrs.db en vez de la base en memoria.
            services.Remove(services.Single(d => d.ServiceType == typeof(DbContextOptions<AppDbContext>)));
            services.AddDbContext<AppDbContext>(o => o.UseSqlite(_conexion));
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
            _conexion.Dispose();
    }
}
