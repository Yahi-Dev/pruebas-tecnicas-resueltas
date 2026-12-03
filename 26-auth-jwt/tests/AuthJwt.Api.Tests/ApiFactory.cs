// PARA USAR ESTE ARCHIVO
// Qué hace: levanta la API completa en memoria para los tests, con SQLite en memoria, una clave JWT de prueba
//           y un Admin inicial de prueba. Trae ayudantes para registrar, hacer login y llamar con el token.
// Dónde va: proyecto de tests (paquete Microsoft.AspNetCore.Mvc.Testing 8.0.34).
// Depende de: Program (necesita "public partial class Program { }" al final de Program.cs) y AppDbContext.

using System.Net.Http.Headers;
using System.Net.Http.Json;
using AuthJwt.Api.Application;
using AuthJwt.Api.Infrastructure;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace AuthJwt.Api.Tests;

public class ApiFactory : WebApplicationFactory<Program>
{
    // Valores SOLO de los tests (el entorno "Testing" no lee appsettings.Development.json).
    public const string AdminEmail = "admin@pruebas.local";
    public const string AdminPassword = "AdminPrueba2026";
    public const string PasswordUsuario = "Clave12345";
    public const string ClaveJwt = "clave-solo-para-los-tests-con-mas-de-32-bytes";

    // SIN ESTO NO FUNCIONA: la base en memoria vive solo mientras esta conexión siga abierta.
    private readonly SqliteConnection _conexion = new("DataSource=:memory:");

    // CAMBIA AQUÍ (en una clase hija): valores de configuración que un test necesita distintos.
    protected virtual IReadOnlyDictionary<string, string> Ajustes { get; } = new Dictionary<string, string>();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        _conexion.Open();

        builder.UseEnvironment("Testing");
        builder.UseSetting("Logging:LogLevel:Default", "Warning");
        builder.UseSetting("Jwt:Clave", ClaveJwt);
        builder.UseSetting("AdminInicial:Email", AdminEmail);
        builder.UseSetting("AdminInicial:Password", AdminPassword);
        foreach (var (clave, valor) in Ajustes)
            builder.UseSetting(clave, valor);

        builder.ConfigureTestServices(services =>
        {
            // SIN ESTO NO FUNCIONA: hay que quitar el DbContextOptions que registró AddBaseDeDatos; si no, usa auth.db.
            services.RemoveAll<DbContextOptions<AppDbContext>>();
            services.AddDbContext<AppDbContext>(opciones => opciones.UseSqlite(_conexion));
        });
    }

    public async Task<HttpResponseMessage> RegistrarAsync(string email, string password = PasswordUsuario) =>
        await CreateClient().PostAsJsonAsync("api/auth/registro", new { email, nombreCompleto = "Usuario de Prueba", password });

    public async Task<LoginRespuesta> LoginAsync(string email, string password)
    {
        var respuesta = await CreateClient().PostAsJsonAsync("api/auth/login", new { email, password });
        respuesta.EnsureSuccessStatusCode();
        return (await respuesta.Content.ReadFromJsonAsync<LoginRespuesta>())!;
    }

    // Un HttpClient que manda "Authorization: Bearer <token>" en todas las peticiones.
    public HttpClient ClienteConToken(string token)
    {
        var cliente = CreateClient();
        cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return cliente;
    }

    public async Task<HttpClient> ClienteAdminAsync() =>
        ClienteConToken((await LoginAsync(AdminEmail, AdminPassword)).Token);

    // Registra un usuario nuevo (rol Usuario) y devuelve un cliente con su token.
    public async Task<HttpClient> ClienteUsuarioNuevoAsync(string email)
    {
        (await RegistrarAsync(email)).EnsureSuccessStatusCode();
        return ClienteConToken((await LoginAsync(email, PasswordUsuario)).Token);
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
            _conexion.Dispose();
    }
}

// La misma API con otros valores de configuración (por ejemplo, una clave JWT corta).
public sealed class ApiConAjustes(Dictionary<string, string> ajustes) : ApiFactory
{
    protected override IReadOnlyDictionary<string, string> Ajustes { get; } = ajustes;
}

// Reloj fijo para el TokenService: permite crear tokens "en el pasado" y probar el vencimiento.
public sealed class RelojFijo(DateTimeOffset ahora) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => ahora;
}
