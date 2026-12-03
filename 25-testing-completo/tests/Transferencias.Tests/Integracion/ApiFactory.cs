// PARA USAR ESTE ARCHIVO
// Qué hace: levanta la API completa en memoria (TestServer, sin puerto) y le cambia lo que no debe ser real en un test:
//           la BD (SQLite en memoria), el reloj, el correo y la lista de sanciones (fakes de Ayudas/).
// Dónde va: proyecto de tests, Integracion/ (paquete Microsoft.AspNetCore.Mvc.Testing 8.0.34).
// Depende de: Program (con "public partial class Program { }" al final de Program.cs), AppDbContext y Ayudas/.
// Uso: public class MisTests(ApiFactory factory) : IClassFixture<ApiFactory>  y luego  factory.CreateClient().

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Transferencias.Api.Application;
using Transferencias.Api.Domain;
using Transferencias.Api.Infrastructure;
using Transferencias.Tests.Ayudas;

namespace Transferencias.Tests.Integracion;

public class ApiFactory : WebApplicationFactory<Program>
{
    public static readonly DateTimeOffset HoraInicial = new(2026, 3, 16, 15, 0, 0, TimeSpan.Zero);

    // SIN ESTO NO FUNCIONA: una sola conexión abierta mientras viva la factory (ver Ayudas/BaseDeDatosEnMemoria.cs).
    private readonly SqliteConnection _conexion = new("DataSource=:memory:");

    public ApiFactory() => _conexion.Open();

    public RelojFalso Reloj { get; } = new(HoraInicial);
    public NotificadorFalso Notificador { get; } = new();
    public ListaSancionesFalsa ListaSanciones { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // Sin esto el entorno es Development y Program.cs sembraría sus cuentas de ejemplo.
        builder.UseEnvironment("Testing");

        // ConfigureTestServices corre DESPUÉS de los registros de Program.cs: aquí se reemplaza lo que haga falta.
        builder.ConfigureTestServices(services =>
        {
            // PASO 1: la BD. SIN ESTO NO FUNCIONA: hay que quitar el DbContextOptions<AppDbContext> que registró
            //         Program.cs (AddDbContext no lo pisa). Si falta, los tests usan el archivo transferencias.db
            //         (aparece en bin/Debug/net8.0) y fallan al azar con "SQLite Error 1: 'table "Cuentas" already
            //         exists'." o con 404, porque las dos clases de tests corren en paralelo contra el mismo archivo.
            services.RemoveAll<DbContextOptions<AppDbContext>>();
            services.AddDbContext<AppDbContext>(opciones => opciones.UseSqlite(_conexion));

            // PASO 2: lo externo y lo no determinista, por fakes. (Sin el RemoveAll también funciona porque gana
            //         el último registro, pero así queda claro qué se reemplaza.)
            services.RemoveAll<TimeProvider>();
            services.AddSingleton<TimeProvider>(Reloj);
            services.RemoveAll<INotificador>();
            services.AddSingleton<INotificador>(Notificador);
            services.RemoveAll<IListaSancionesClient>();
            services.AddSingleton<IListaSancionesClient>(ListaSanciones);
        });
    }

    // Deja la BD vacía y los fakes como nuevos. Lo llama InitializeAsync de cada clase de tests (IAsyncLifetime).
    // OJO: EnsureDeleted no sirve con SQLite en memoria (no hay archivo que borrar): se borran las filas.
    public async Task ReiniciarAsync()
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.Transferencias.ExecuteDeleteAsync();
        await db.Cuentas.ExecuteDeleteAsync();

        Reloj.Fijar(HoraInicial);
        Notificador.Enviadas.Clear();
        ListaSanciones.Reiniciar();
    }

    public async Task<Cuenta> AgregarCuentaAsync(Cuenta cuenta)
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.Cuentas.Add(cuenta);
        await db.SaveChangesAsync();
        return cuenta;
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
            _conexion.Dispose();
    }
}
