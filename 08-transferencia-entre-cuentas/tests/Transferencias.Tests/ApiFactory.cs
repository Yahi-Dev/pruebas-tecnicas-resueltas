// PARA USAR ESTE ARCHIVO
// Qué hace: levanta la API completa en memoria para tests de integración, cambiando la base por SQLite en memoria.
// Dónde va: proyecto de tests (paquete Microsoft.AspNetCore.Mvc.Testing 8.0.34).
// Depende de: Program (necesita "public partial class Program { }" al final de Program.cs) y AppDbContext.
// Uso: public class MisTests : IClassFixture<ApiFactory>  y luego  factory.CreateClient().

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Transferencias.Api.Infrastructure;

namespace Transferencias.Tests;

public class ApiFactory : WebApplicationFactory<Program>
{
    private readonly SqliteConnection _conexion = new("DataSource=:memory:");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        _conexion.Open();

        builder.ConfigureServices(services =>
        {
            // SIN ESTO NO FUNCIONA: hay que quitar el DbContextOptions que registró Program.cs;
            // si no, los tests usarían el archivo transferencias.db en vez de la base en memoria.
            var registrado = services.Single(d => d.ServiceType == typeof(DbContextOptions<AppDbContext>));
            services.Remove(registrado);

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
