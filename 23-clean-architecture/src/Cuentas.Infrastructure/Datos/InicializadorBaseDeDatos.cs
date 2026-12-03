// PARA USAR ESTE ARCHIVO
// Qué hace: aplica las migraciones pendientes y siembra tres cuentas si la base está vacía.
// Dónde va: Cuentas.Infrastructure/Datos/ (sabe de EF Core: no puede ir en Application).
// Uso: en Program.cs, después de builder.Build():  await app.Services.InicializarBaseDeDatosAsync();

using Cuentas.Domain.Cuentas;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Cuentas.Infrastructure.Datos;

public static class InicializadorBaseDeDatos
{
    public static async Task InicializarBaseDeDatosAsync(this IServiceProvider servicios)
    {
        // SIN ESTO NO FUNCIONA: el DbContext es Scoped. Pedirlo directo a app.Services en Development da
        // "Cannot resolve scoped service 'Cuentas.Infrastructure.Datos.AppDbContext' from root provider."
        using var scope = servicios.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.Database.MigrateAsync();

        if (await db.Cuentas.AnyAsync())
            return;

        // Hasta los datos de ejemplo pasan por Cuenta.Abrir: también cumplen las reglas del dominio.
        var hoy = scope.ServiceProvider.GetRequiredService<TimeProvider>().GetUtcNow().UtcDateTime;
        db.Cuentas.AddRange(
            Cuenta.Abrir("1000000001", "Ana Martínez", TipoCuenta.Ahorro, 25_000m, hoy),
            Cuenta.Abrir("1000000002", "Luis Rodríguez", TipoCuenta.Corriente, 8_500m, hoy),
            Cuenta.Abrir("1000000003", "Carmen Peña", TipoCuenta.Ahorro, 1_200m, hoy));
        await db.SaveChangesAsync();
    }
}
