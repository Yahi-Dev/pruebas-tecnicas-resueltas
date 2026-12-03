// PARA USAR ESTE ARCHIVO
// Qué hace: clases del Options pattern (una por sección de appsettings.json) con validación por DataAnnotations.
// Dónde va: Configuracion/
// Depende de: appsettings.json (secciones Paginacion, Cache, RateLimit y Cors).
// Registrar: builder.Services.AddOpcionesValidadas(builder.Configuration); (Configuracion/ExtensionesServicios.cs)
// OJO: si un valor no cumple, la API NO arranca (ValidateOnStart) y el error dice la clase y la propiedad.

using System.ComponentModel.DataAnnotations;

namespace Cuentas.Api.Configuracion;

public sealed class PaginacionOptions
{
    public const string Seccion = "Paginacion";

    [Range(1, 100)]
    public int TamanoPorDefecto { get; set; } = 10;

    // Tope de tamanoPagina: si el cliente pide más, se devuelve este máximo.
    [Range(1, 1000)]
    public int TamanoMaximo { get; set; } = 50;
}

public sealed class CacheOptions
{
    public const string Seccion = "Cache";

    [Range(1, 86_400)]
    public int ExpiracionSegundos { get; set; } = 60;
}

public sealed class RateLimitOptions
{
    public const string Seccion = "RateLimit";
    public const string Politica = "por-ip";

    // Por defecto: 100 peticiones cada 10 segundos por IP.
    [Range(1, 100_000)]
    public int PermisosPorVentana { get; set; } = 100;

    [Range(1, 3_600)]
    public int VentanaSegundos { get; set; } = 10;
}

public sealed class CorsOrigenesOptions
{
    public const string Seccion = "Cors";
    public const string Politica = "frontends";

    // OJO: debe empezar vacío; si trae valores, el binder SUMA los de appsettings.json en vez de reemplazarlos.
    [Required, MinLength(1)]
    public string[] OrigenesPermitidos { get; set; } = [];
}
