// PARA USAR ESTE ARCHIVO
// Qué hace: levanta la API completa en memoria para los tests de integración, con su propia base SQLite en un archivo
//           temporal y el worker de intereses apagado (para que no cambie los saldos mientras corren los tests).
// Dónde va: tests/Procesos.Tests/ (paquete Microsoft.AspNetCore.Mvc.Testing 8.0.34).
// Depende de: "public partial class Program { }" al final de Program.cs.
// Uso: public class MisTests : IClassFixture<ApiFactory>  y luego  factory.CreateClient().

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;

namespace Procesos.Tests;

public class ApiFactory : WebApplicationFactory<Program>
{
    private readonly string _archivo = Path.Combine(Path.GetTempPath(), $"procesos-tests-{Guid.NewGuid():N}.db");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // OJO: un archivo y no "DataSource=:memory:" con una sola conexión abierta: aquí el trabajo de Hangfire escribe
        //      desde otro hilo mientras el test hace peticiones, y una SqliteConnection no se puede usar desde dos hilos.
        builder.UseSetting("ConnectionStrings:Procesos", $"Data Source={_archivo}");
        builder.UseSetting("Procesos:Intereses:Habilitado", "false");
        builder.UseSetting("Logging:LogLevel:Default", "Warning");
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (!disposing)
            return;

        // SIN ESTO NO FUNCIONA: el pool de conexiones deja el archivo abierto y File.Delete falla con
        // "The process cannot access the file ... because it is being used by another process".
        SqliteConnection.ClearAllPools();
        File.Delete(_archivo);
    }
}
