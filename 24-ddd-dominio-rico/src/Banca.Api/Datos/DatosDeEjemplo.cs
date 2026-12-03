// PARA USAR ESTE ARCHIVO
// Qué hace: crea la base y siembra cinco cuentas si está vacía. Hasta los datos de ejemplo pasan por los métodos
//           del dominio: también cumplen las reglas.
// Uso: en Program.cs, después de builder.Build():  await app.Services.InicializarBaseDeDatosAsync();
// OJO: EnsureCreated para no distraer del dominio. Con migraciones, como en el proyecto 23, se usa MigrateAsync.

using Banca.Domain.Comun;
using Banca.Domain.Cuentas;
using Microsoft.EntityFrameworkCore;

namespace Banca.Api.Datos;

public static class DatosDeEjemplo
{
    public static async Task InicializarBaseDeDatosAsync(this IServiceProvider servicios)
    {
        using var scope = servicios.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<BancaDbContext>();
        await db.Database.EnsureCreatedAsync();

        if (await db.Cuentas.AnyAsync())
            return;

        var hoy = scope.ServiceProvider.GetRequiredService<TimeProvider>().GetUtcNow().UtcDateTime;

        var ana = Cuenta.Abrir("1000000001", "Ana Martínez", Moneda.DOP, hoy);
        ana.Depositar(Dinero.De(25_000m, Moneda.DOP), hoy, "Depósito inicial");

        var luis = Cuenta.Abrir("1000000002", "Luis Rodríguez", Moneda.DOP, hoy);
        luis.Depositar(Dinero.De(8_500m, Moneda.DOP), hoy, "Depósito inicial");

        var carmen = Cuenta.Abrir("1000000003", "Carmen Peña", Moneda.DOP, hoy);
        carmen.Depositar(Dinero.De(1_200m, Moneda.DOP), hoy, "Depósito inicial");

        var jose = Cuenta.Abrir("1000000004", "José Fernández", Moneda.USD, hoy);
        jose.Depositar(Dinero.De(3_000m, Moneda.USD), hoy, "Depósito inicial");

        var rosa = Cuenta.Abrir("1000000005", "Rosa Castillo", Moneda.DOP, hoy);
        rosa.Depositar(Dinero.De(2_000m, Moneda.DOP), hoy, "Depósito inicial");
        rosa.Bloquear("Documentos vencidos", hoy);

        Cuenta[] cuentas = [ana, luis, carmen, jose, rosa];

        // Los datos de ejemplo no avisan a nadie.
        foreach (var cuenta in cuentas)
            cuenta.LimpiarEventos();

        db.Cuentas.AddRange(cuentas);
        await db.SaveChangesAsync();
    }
}
