// PARA USAR ESTE ARCHIVO
// Qué hace: ADAPTER. El resto del sistema habla con IBuroCredito: le pasa la cédula como la escribimos nosotros
//           ("402-1234567-8") y recibe un ReporteCredito. BuroCreditoAdapter traduce eso al formato del buró viejo
//           y su respuesta de vuelta. Si mañana cambian el buró por un servicio REST, solo cambia esta clase.
// Dónde va: Adapter/ (en una API: IBuroCredito y ReporteCredito en Application/, el adapter en Infrastructure/)
// Registrar: services.AddSingleton<ServicioBuroLegado>(); services.AddScoped<BuroCreditoAdapter>();
//            (en Registro.cs se ve cómo se le pone encima el Decorator de caché)
// VA CONECTADO CON: Adapter/ServicioBuroLegado.cs y Decorator/BuroCreditoConCache.cs.

using System.Globalization;
using Microsoft.Extensions.Logging;

namespace Patrones.Adapter;

public enum NivelRiesgo
{
    Bajo,
    Medio,
    Alto
}

public sealed record ReporteCredito(string Cedula, int Puntaje, NivelRiesgo Riesgo, decimal DeudaTotal, int CuentasEnAtraso);

public class BuroNoDisponibleException(string mensaje) : Exception(mensaje);

public interface IBuroCredito
{
    // Devuelve null si la persona no tiene historial.
    Task<ReporteCredito?> ConsultarAsync(string cedula, CancellationToken ct = default);
}

public class BuroCreditoAdapter(ServicioBuroLegado buro, ILogger<BuroCreditoAdapter> logger) : IBuroCredito
{
    public Task<ReporteCredito?> ConsultarAsync(string cedula, CancellationToken ct = default)
    {
        // PASO 1: lo que entra. "402-1234567-8" -> "40212345678", que es lo que entiende el buró.
        var soloDigitos = cedula.Replace("-", string.Empty).Trim();
        if (soloDigitos.Length != 11 || !soloDigitos.All(char.IsAsciiDigit))
            throw new ArgumentException($"La cédula '{cedula}' no tiene 11 dígitos.", nameof(cedula));

        // PASO 2: la llamada al sistema viejo. Es síncrona; la interfaz es async para que el día que lo cambien por
        // uno HTTP no haya que tocar a nadie más.
        logger.LogInformation("Consultando el buró de crédito para la cédula {Cedula}", cedula);
        var respuesta = buro.ConsultarHistorial(soloDigitos);

        // PASO 3: lo que sale. "00|40212345678|0615|C|380000.50|02" -> ReporteCredito.
        var campos = respuesta.Split('|');
        ReporteCredito? reporte = campos[0] switch
        {
            "00" when campos.Length == 6 => new ReporteCredito(
                cedula,
                int.Parse(campos[2], CultureInfo.InvariantCulture),
                ARiesgo(campos[3]),
                // OJO: InvariantCulture. El buró manda punto decimal; en un servidor con cultura es-ES el punto es
                //      separador de miles y "380000.50" se leería como 38000050.
                decimal.Parse(campos[4], CultureInfo.InvariantCulture),
                int.Parse(campos[5], CultureInfo.InvariantCulture)),
            "01" => null,
            "99" => throw new BuroNoDisponibleException("El buró de crédito no está disponible. Intenta de nuevo en unos minutos."),
            _ => throw new FormatException($"El buró respondió algo que no se entiende: '{respuesta}'.")
        };
        return Task.FromResult(reporte);
    }

    // Las letras del buró -> nuestro nivel de riesgo.
    private static NivelRiesgo ARiesgo(string categoria) => categoria switch
    {
        "A" or "B" => NivelRiesgo.Bajo,
        "C" => NivelRiesgo.Medio,
        "D" or "E" => NivelRiesgo.Alto,
        _ => throw new FormatException($"Categoría de riesgo desconocida: '{categoria}'.")
    };
}
