// PARA USAR ESTE ARCHIVO
// Qué hace: levanta la API completa en memoria para los tests de integración, con una base InMemory propia.
// Dónde va: tests/Tests/Common/
// Depende de: Program.cs (necesita "public partial class Program { }") y AppDbContext.
// Registrar: nada. Se usa con IClassFixture<ApiFactory> en cada clase de tests de integración.

using Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Tests.Common;

public class ApiFactory : WebApplicationFactory<Program>
{
    // Una base distinta por factory para que las clases de tests no se pisen entre sí.
    private readonly string _nombreBaseDeDatos = $"Tests-{Guid.NewGuid()}";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.ConfigureServices(services =>
        {
            // PASO 1: quitar el DbContext que registró Program.cs (Sqlite o SqlServer).
            // SIN ESTO NO FUNCIONA: si no se quita, los tests escriben en app.db o en SQL Server.
            var registro = services.SingleOrDefault(d => d.ServiceType == typeof(DbContextOptions<AppDbContext>));
            if (registro is not null)
                services.Remove(registro);

            // PASO 2: registrar uno en memoria.
            services.AddDbContext<AppDbContext>(o => o.UseInMemoryDatabase(_nombreBaseDeDatos));
        });
    }
}
