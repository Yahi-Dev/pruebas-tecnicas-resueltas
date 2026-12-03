// PARA USAR ESTE ARCHIVO
// Qué hace: registra en DI todo el proyecto, con el ciclo de vida de cada cosa y los Decorators puestos encima.
// En una API: copia estas líneas a Program.cs (builder.Services...) o llama builder.Services.AgregarPatrones().
// SIN ESTO NO FUNCIONA: antes hay que registrar el AppDbContext con AddDbContext. Si falta sale "Unable to resolve
//                       service for type 'Patrones.Datos.AppDbContext' while attempting to activate
//                       'Patrones.Repositorio.UnitOfWork'."
// VA CONECTADO CON: Program.cs (la demo) y tests/Patrones.Tests/Comun.cs (los tests usan el mismo registro).

using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Patrones.Adapter;
using Patrones.Decorator;
using Patrones.Factory;
using Patrones.Observer;
using Patrones.Repositorio;
using Patrones.Servicios;
using Patrones.Singleton;

namespace Patrones;

public static class Registro
{
    public static IServiceCollection AgregarPatrones(this IServiceCollection services)
    {
        // PASO 1: Singleton. Una sola instancia para toda la app: cosas sin estado, o con estado que se comparte a
        // propósito (la tasa del día, la caché).
        // OJO: un Singleton nunca recibe algo Scoped (como el DbContext) en el constructor. En Development sale
        //      "Cannot consume scoped service 'Patrones.Datos.AppDbContext' from singleton '...'".
        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton<TasaDeCambio>();
        services.AddSingleton<ComisionFactory>();
        services.AddSingleton<ServicioBuroLegado>();
        services.AddMemoryCache();

        // PASO 2: Repository + Unit of Work. Scoped, como el DbContext: uno por petición.
        // El Decorator de log va encima del repositorio de EF Core (se registra a mano: ver CuentaRepositoryConLog.cs).
        services.AddScoped<CuentaRepository>();
        services.AddScoped<ICuentaRepository>(sp => new CuentaRepositoryConLog(
            sp.GetRequiredService<CuentaRepository>(), sp.GetRequiredService<ILogger<CuentaRepositoryConLog>>()));
        services.AddScoped<ITransaccionRepository, TransaccionRepository>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();

        // PASO 3: Adapter, con el Decorator de caché encima. Quien pide IBuroCredito recibe la caché, que por dentro
        // llama al adapter, que por dentro llama al buró viejo.
        services.AddScoped<BuroCreditoAdapter>();
        services.AddScoped<IBuroCredito>(sp => new BuroCreditoConCache(
            sp.GetRequiredService<BuroCreditoAdapter>(), sp.GetRequiredService<IMemoryCache>()));

        // PASO 4: Observer. Una línea por observador; se avisa en este orden.
        services.AddScoped<INotificador, NotificadorLog>();
        services.AddScoped<ITransferenciaObserver, AlertaTransaccionGrande>();
        services.AddScoped<ITransferenciaObserver, AvisoAlCliente>();

        // PASO 5: los servicios que usan todo lo anterior.
        services.AddScoped<TransferenciaService>();
        services.AddScoped<ComisionService>();

        // El Builder no se registra: guarda estado mientras se arma, así que se crea con new cada vez.
        return services;
    }
}
