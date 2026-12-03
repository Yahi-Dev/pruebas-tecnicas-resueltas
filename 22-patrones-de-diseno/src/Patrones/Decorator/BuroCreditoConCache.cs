// PARA USAR ESTE ARCHIVO
// Qué hace: DECORATOR con caché. Envuelve al buró (el Adapter) y guarda cada reporte unas horas: cada consulta al buró
//           se paga y el historial de una persona no cambia de un minuto a otro. Quien usa IBuroCredito no se entera.
// Dónde va: Decorator/ (en una API, Infrastructure/)
// Registrar: services.AddMemoryCache(); y la línea de IBuroCredito que está en Registro.cs.
// OJO: no le pongas caché al repositorio de cuentas: las entidades van atadas al DbContext de su petición y el saldo
//      cambia con cada movimiento. La caché va bien con datos que cambian poco y se leen mucho.
// VA CONECTADO CON: Adapter/BuroCreditoAdapter.cs (el de adentro).

using Microsoft.Extensions.Caching.Memory;
using Patrones.Adapter;

namespace Patrones.Decorator;

public class BuroCreditoConCache(IBuroCredito interno, IMemoryCache cache) : IBuroCredito
{
    // CAMBIA AQUÍ: cuánto tiempo se guarda un reporte.
    public static readonly TimeSpan Duracion = TimeSpan.FromHours(12);

    public async Task<ReporteCredito?> ConsultarAsync(string cedula, CancellationToken ct = default)
    {
        // Con guiones o sin guiones es la misma persona: la misma entrada en la caché.
        var clave = "buro:" + cedula.Replace("-", string.Empty).Trim();
        if (cache.TryGetValue(clave, out ReporteCredito? guardado))
            return guardado;

        var reporte = await interno.ConsultarAsync(cedula, ct);

        // OJO: "sin historial" (null) no se guarda: si mañana saca su primer préstamo, que aparezca.
        if (reporte is not null)
            cache.Set(clave, reporte, Duracion);
        return reporte;
    }
}
