// PARA USAR ESTE ARCHIVO
// Qué hace: registra AppDbContext con Sqlite o SqlServer según "Database:Provider", y al arrancar crea la BD
//           (EnsureCreated) y siembra cuentas de ejemplo si la tabla está vacía.
// Dónde va: Infrastructure/
// Depende de: AppDbContext, Domain/Cuenta.cs, appsettings.json (secciones Database y ConnectionStrings).
// Registrar: builder.Services.AddBaseDeDatos(builder.Configuration); y await app.InicializarBaseDeDatosAsync(); en Program.cs

using Cuentas.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace Cuentas.Api.Infrastructure;

public static class BaseDeDatosExtensions
{
    public static IServiceCollection AddBaseDeDatos(this IServiceCollection services, IConfiguration configuracion)
    {
        // CAMBIA AQUÍ (en appsettings.json o variable de entorno Database__Provider): Sqlite | SqlServer.
        var proveedor = configuracion["Database:Provider"] ?? "Sqlite";
        var usarSqlServer = proveedor.Equals("SqlServer", StringComparison.OrdinalIgnoreCase);
        if (!usarSqlServer && !proveedor.Equals("Sqlite", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException($"Database:Provider '{proveedor}' no es válido. Usa Sqlite o SqlServer.");

        var cadena = configuracion.GetConnectionString(usarSqlServer ? "SqlServer" : "Sqlite")
            ?? throw new InvalidOperationException($"Falta ConnectionStrings:{proveedor} en appsettings.json.");

        services.AddDbContext<AppDbContext>(opciones =>
        {
            if (usarSqlServer)
                // OJO: reintenta si SQL Server todavía está arrancando (típico al levantar docker-compose).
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

        // PASO 1: crea la BD y las tablas si no existen (en el README está por qué EnsureCreated y no migraciones).
        await db.Database.EnsureCreatedAsync();

        // PASO 2: datos de ejemplo solo si la tabla está vacía. Los tests lo apagan con Database:SembrarDatos=false.
        if (!app.Configuration.GetValue("Database:SembrarDatos", true) || await db.Cuentas.AnyAsync())
            return;

        // CAMBIA AQUÍ: tus datos semilla.
        var cuentas = new List<Cuenta>
        {
            Cuenta.Abrir("1000000001", "María Fernández", TipoCuenta.Ahorro, 25_000m),
            Cuenta.Abrir("1000000002", "José Martínez", TipoCuenta.Corriente, 8_500.50m),
            Cuenta.Abrir("1000000003", "Ana Rodríguez", TipoCuenta.Ahorro, 120_000m),
            Cuenta.Abrir("1000000004", "Carlos Pérez", TipoCuenta.Corriente, 0m),
            Cuenta.Abrir("1000000005", "Luisa Gómez", TipoCuenta.Ahorro, 3_200.75m),
            Cuenta.Abrir("1000000006", "Pedro Sánchez", TipoCuenta.Corriente, 45_000m),
            Cuenta.Abrir("1000000007", "Carmen Díaz", TipoCuenta.Ahorro, 980.10m),
            Cuenta.Abrir("1000000008", "Rafael Núñez", TipoCuenta.Corriente, 15_750m),
            Cuenta.Abrir("1000000009", "Yolanda Castillo", TipoCuenta.Ahorro, 62_300m),
            Cuenta.Abrir("1000000010", "Miguel Ramírez", TipoCuenta.Corriente, 1_200m),
            Cuenta.Abrir("1000000011", "Rosa Peña", TipoCuenta.Ahorro, 7_450.25m),
            Cuenta.Abrir("1000000012", "Juan Almonte", TipoCuenta.Corriente, 300m)
        };

        // Dos cuentas inactivas para probar el filtro ?activa=false.
        foreach (var inactiva in cuentas.Where(c => c.NumeroCuenta is "1000000004" or "1000000010"))
            inactiva.Actualizar(inactiva.Titular, inactiva.Tipo, activa: false);

        db.Cuentas.AddRange(cuentas);
        await db.SaveChangesAsync();
    }
}
