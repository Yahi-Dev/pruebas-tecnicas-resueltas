// PARA USAR ESTE ARCHIVO
// Qué hace: registra lo de la capa Infrastructure: el DbContext y las implementaciones de las interfaces de
//           Application. Program.cs solo llama builder.Services.AddInfrastructure(builder.Configuration).
// Dónde va: raíz de Cuentas.Infrastructure/
// SIN ESTO NO FUNCIONA: sin AddInfrastructure, Application pide ICuentaRepository y nadie lo da:
//   "Unable to resolve service for type 'Cuentas.Application.Abstracciones.ICuentaRepository' while attempting to
//   activate 'Cuentas.Application.Cuentas.CuentaService'."

using Cuentas.Application.Abstracciones;
using Cuentas.Infrastructure.Datos;
using Cuentas.Infrastructure.Repositorios;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Cuentas.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuracion)
    {
        // CAMBIA AQUÍ: con SQL Server, el paquete Microsoft.EntityFrameworkCore.SqlServer, UseSqlServer(...) y migraciones
        //              nuevas (las de Datos/Migraciones son de SQLite).
        var conexion = configuracion.GetConnectionString("Cuentas")
            ?? throw new InvalidOperationException("Falta ConnectionStrings:Cuentas en appsettings.json.");
        services.AddDbContext<AppDbContext>(opciones => opciones.UseSqlite(conexion));

        services.AddScoped<ICuentaRepository, CuentaRepository>();
        return services;
    }
}
