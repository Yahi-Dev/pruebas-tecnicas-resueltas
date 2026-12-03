// PARA USAR ESTE ARCHIVO
// Qué hace: registra AppDbContext con Sqlite o SqlServer según "Database:Provider"; al arrancar crea la BD
//           (EnsureCreated) y siembra el usuario Admin con el email y la contraseña de la configuración.
// Dónde va: Infrastructure/
// Depende de: AppDbContext, IPasswordHasher<Usuario>, appsettings.json (Database, ConnectionStrings)
//             y appsettings.Development.json (AdminInicial).
// Registrar: builder.Services.AddBaseDeDatos(builder.Configuration); y await app.InicializarBaseDeDatosAsync(); en Program.cs

using AuthJwt.Api.Application;
using AuthJwt.Api.Domain;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace AuthJwt.Api.Infrastructure;

public static class BaseDeDatosExtensions
{
    public static IServiceCollection AddBaseDeDatos(this IServiceCollection services, IConfiguration configuracion)
    {
        // CAMBIA AQUÍ (en appsettings.json o con --Database:Provider=SqlServer): Sqlite | SqlServer.
        var proveedor = configuracion["Database:Provider"] ?? "Sqlite";
        var usarSqlServer = proveedor.Equals("SqlServer", StringComparison.OrdinalIgnoreCase);
        if (!usarSqlServer && !proveedor.Equals("Sqlite", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException($"Database:Provider '{proveedor}' no es válido. Usa Sqlite o SqlServer.");

        var cadena = configuracion.GetConnectionString(usarSqlServer ? "SqlServer" : "Sqlite")
            ?? throw new InvalidOperationException($"Falta ConnectionStrings:{proveedor} en appsettings.json.");

        services.AddDbContext<AppDbContext>(opciones =>
        {
            if (usarSqlServer)
                opciones.UseSqlServer(cadena, sql => sql.EnableRetryOnFailure());
            else
                opciones.UseSqlite(cadena);
        });

        return services;
    }

    public static async Task InicializarBaseDeDatosAsync(this WebApplication app)
    {
        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        // PASO 1: crea la BD y la tabla si no existen (para una prueba alcanza; en un proyecto real, migraciones).
        await db.Database.EnsureCreatedAsync();

        // PASO 2: el Admin inicial sale de la configuración, nunca del código.
        // OJO: en desarrollo está en appsettings.Development.json; en producción va en variables de entorno
        //      (AdminInicial__Email, AdminInicial__Password) y se cambia la contraseña después del primer login.
        var email = app.Configuration["AdminInicial:Email"];
        var password = app.Configuration["AdminInicial:Password"];
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            app.Logger.LogWarning("No hay AdminInicial en la configuración: no se crea el usuario Admin.");
            return;
        }

        email = UsuarioService.NormalizarEmail(email);
        if (await db.Usuarios.AnyAsync(u => u.Email == email))
            return;

        var admin = new Usuario
        {
            Email = email,
            NombreCompleto = app.Configuration["AdminInicial:NombreCompleto"] ?? "Administrador",
            Rol = Roles.Admin
        };
        // VA CONECTADO CON: Program.cs, donde se registra IPasswordHasher<Usuario>.
        admin.PasswordHash = scope.ServiceProvider.GetRequiredService<IPasswordHasher<Usuario>>().HashPassword(admin, password);

        db.Usuarios.Add(admin);
        await db.SaveChangesAsync();
        app.Logger.LogInformation("Usuario Admin inicial creado con id {UsuarioId}", admin.Id);
    }
}
