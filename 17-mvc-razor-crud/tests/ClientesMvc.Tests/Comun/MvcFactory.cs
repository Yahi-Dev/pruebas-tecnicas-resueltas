// PARA USAR ESTE ARCHIVO
// Qué hace: levanta la app MVC completa en memoria (WebApplicationFactory) con SQLite en memoria en vez de clientes.db.
// Dónde va: tests/ClientesMvc.Tests/Comun/
// Depende de: Program.cs (necesita "public partial class Program { }") y AppDbContext.
// Se usa así: public class MisTests : IClassFixture<MvcFactory>

using ClientesMvc.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ClientesMvc.Tests.Comun;

public class MvcFactory : WebApplicationFactory<Program>
{
    // OJO: la base SQLite en memoria vive mientras la conexión esté abierta; por eso es una sola para toda la factory.
    private readonly SqliteConnection _conexion = new("DataSource=:memory:");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        _conexion.Open();

        builder.ConfigureServices(services =>
        {
            // PASO 1: quitar el DbContext que registró Program.cs (clientes.db o SQL Server).
            // SIN ESTO NO FUNCIONA: los tests escribirían en la base real.
            var registro = services.SingleOrDefault(d => d.ServiceType == typeof(DbContextOptions<AppDbContext>));
            if (registro is not null)
                services.Remove(registro);

            // PASO 2: registrar uno con la conexión en memoria. Program.cs hace EnsureCreated y carga la semilla.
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
