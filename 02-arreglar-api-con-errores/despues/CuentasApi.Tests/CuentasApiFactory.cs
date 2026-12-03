// PARA USAR ESTE ARCHIVO
// Qué hace: levanta la API en memoria para los tests, con SQLite en memoria y el cliente de tasas apuntando al TestServer.
// Dónde va: proyecto de tests (CuentasApi.Tests/).
// Depende de: Program (con public partial class Program { }), AppDbContext, TasaCambioService, ContadorDeConsultas.
// Registrar: en cada clase de tests con IClassFixture<CuentasApiFactory> (una BD nueva por clase).

using CuentasApi.Data;
using CuentasApi.Models;
using CuentasApi.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace CuentasApi.Tests;

public class CuentasApiFactory : WebApplicationFactory<Program>
{
    // OJO: BD en memoria con nombre propio y Cache=Shared: cada DbContext abre SU conexión a la misma BD.
    // Con una sola conexión ":memory:" compartida, las peticiones en paralelo del test de concurrencia chocarían
    // en la misma conexión (SqliteConnection no es thread-safe).
    private readonly string _cadena = $"Data Source=cuentas-{Guid.NewGuid():N};Mode=Memory;Cache=Shared";

    // SIN ESTO NO FUNCIONA: si se cierra la última conexión, la BD en memoria desaparece y sale
    // "SQLite Error 1: 'no such table: Cuentas'". Esta conexión solo la mantiene viva mientras dure la factory.
    private readonly SqliteConnection _conexionViva;

    public ContadorDeConsultas Contador { get; } = new();

    public CuentasApiFactory()
    {
        _conexionViva = new SqliteConnection(_cadena);
        _conexionViva.Open();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureServices(services =>
        {
            // PASO 1: quitar el DbContextOptions que registró Program.cs y poner SQLite en memoria + el contador.
            // CAMBIA AQUÍ: AppDbContext por tu DbContext.
            var opciones = services.Single(d => d.ServiceType == typeof(DbContextOptions<AppDbContext>));
            services.Remove(opciones);
            services.AddDbContext<AppDbContext>(o => o.UseSqlite(_cadena).AddInterceptors(Contador));

            // PASO 2: el cliente de tasas llama a api/tasas-falsas/usd de esta misma API, pero por el TestServer en memoria
            // (en los tests no hay puerto abierto). Program.cs ya puso BaseAddress y Timeout; aquí solo cambia el handler.
            services.AddHttpClient<ITasaCambioService, TasaCambioService>()
                .ConfigurePrimaryHttpMessageHandler(sp => ((TestServer)sp.GetRequiredService<IServer>()).CreateHandler());
        });
    }

    // Crea una factory hija con un valor de configuración cambiado (misma BD). Úsala con "using".
    public WebApplicationFactory<Program> ConConfiguracion(string clave, string valor) =>
        WithWebHostBuilder(b => b.ConfigureAppConfiguration((_, config) =>
            config.AddInMemoryCollection(new Dictionary<string, string?> { [clave] = valor })));

    // Crea una cuenta nueva (con su propio cliente) para que los tests que mueven dinero no toquen los datos semilla.
    public async Task<int> CrearCuentaAsync(decimal saldo)
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var cuenta = new Cuenta
        {
            Numero = $"T-{Guid.NewGuid():N}"[..20],
            Saldo = saldo,
            Cliente = new Cliente { Nombre = "Cliente de prueba" }
        };
        db.Cuentas.Add(cuenta);
        await db.SaveChangesAsync();
        return cuenta.Id;
    }

    public async Task<decimal> LeerSaldoAsync(int cuentaId)
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        return await db.Cuentas.Where(c => c.Id == cuentaId).Select(c => c.Saldo).SingleAsync();
    }

    public async Task<int> ContarAsync<T>(Func<AppDbContext, IQueryable<T>> consulta)
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        return await consulta(db).CountAsync();
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
            _conexionViva.Dispose();
    }
}
