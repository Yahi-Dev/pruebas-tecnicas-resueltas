// PARA USAR ESTE ARCHIVO
// Qué hace: DECORATOR. Envuelve al repositorio de cuentas y anota en el log cuánto tardó cada consulta, sin tocar
//           CuentaRepository y sin que los servicios se enteren: implementa la misma interfaz y le pasa cada llamada
//           al de adentro.
// Dónde va: Decorator/ (en una API, Infrastructure/)
// Registrar (a mano, sin paquetes extra):
//   services.AddScoped<CuentaRepository>();
//   services.AddScoped<ICuentaRepository>(sp => new CuentaRepositoryConLog(
//       sp.GetRequiredService<CuentaRepository>(), sp.GetRequiredService<ILogger<CuentaRepositoryConLog>>()));
// OJO: con AddScoped<ICuentaRepository, CuentaRepositoryConLog>() el decorator pide un ICuentaRepository y DI le
//      vuelve a dar otro decorator: "A circular dependency was detected for the service of type ...ICuentaRepository".
// VA CONECTADO CON: Repositorio/Repositorios.cs y Registro.cs.

using System.Diagnostics;
using Microsoft.Extensions.Logging;
using Patrones.Dominio;
using Patrones.Repositorio;
using Patrones.Specification;

namespace Patrones.Decorator;

public class CuentaRepositoryConLog(ICuentaRepository interno, ILogger<CuentaRepositoryConLog> logger) : ICuentaRepository
{
    // CAMBIA AQUÍ: desde cuántos milisegundos una consulta va al log como Warning.
    private const double MilisegundosLenta = 500;

    public Task<Cuenta?> ObtenerPorIdAsync(int id, CancellationToken ct = default) =>
        MedirAsync($"ObtenerPorId({id})", () => interno.ObtenerPorIdAsync(id, ct));

    public Task<Cuenta?> ObtenerPorNumeroAsync(string numero, CancellationToken ct = default) =>
        MedirAsync($"ObtenerPorNumero({numero})", () => interno.ObtenerPorNumeroAsync(numero, ct));

    public Task<IReadOnlyList<Cuenta>> ListarAsync(Specification<Cuenta> especificacion, CancellationToken ct = default) =>
        MedirAsync($"Listar({especificacion.GetType().Name})", () => interno.ListarAsync(especificacion, ct));

    private async Task<T> MedirAsync<T>(string operacion, Func<Task<T>> llamar)
    {
        var inicio = Stopwatch.GetTimestamp();
        try
        {
            return await llamar();
        }
        finally
        {
            var milisegundos = Math.Round(Stopwatch.GetElapsedTime(inicio).TotalMilliseconds, 1);
            logger.Log(milisegundos >= MilisegundosLenta ? LogLevel.Warning : LogLevel.Information,
                "Repositorio de cuentas: {Operacion} en {Milisegundos} ms", operacion, milisegundos);
        }
    }
}
