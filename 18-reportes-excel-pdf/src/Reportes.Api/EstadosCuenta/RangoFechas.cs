// PARA USAR ESTE ARCHIVO
// Qué hace: el filtro ?desde=yyyy-MM-dd&hasta=yyyy-MM-dd con sus reglas: las dos fechas son obligatorias, desde no puede ser
//           posterior a hasta y el período no pasa de un año.
// Dónde va: EstadosCuenta/
// Se usa así: public IActionResult Accion(int id, [FromQuery] RangoFechas rango)
// OJO: con [ApiController], si una regla falla la acción ni se ejecuta: ASP.NET Core responde 400 con
//      ValidationProblemDetails ({"errors": {"Hasta": ["El período máximo es de un año."]}}).

using System.ComponentModel.DataAnnotations;

namespace Reportes.Api.EstadosCuenta;

public class RangoFechas : IValidatableObject
{
    // DateOnly? y no DateOnly: si falta en la URL, [Required] lo detecta; con DateOnly llegaría 01/01/0001 sin error.
    [Required(ErrorMessage = "La fecha desde es obligatoria (formato yyyy-MM-dd).")]
    public DateOnly? Desde { get; set; }

    [Required(ErrorMessage = "La fecha hasta es obligatoria (formato yyyy-MM-dd).")]
    public DateOnly? Hasta { get; set; }

    // Corre después de [Required]: si alguna fecha falta o no se pudo leer, MVC no llega hasta aquí.
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Desde > Hasta)
            yield return new ValidationResult("La fecha desde no puede ser posterior a la fecha hasta.", [nameof(Desde)]);
        // CAMBIA AQUÍ: el período máximo. 2026-01-01 a 2026-12-31 pasa; 2026-01-01 a 2027-01-01 ya no.
        else if (Hasta >= Desde!.Value.AddYears(1))
            yield return new ValidationResult("El período máximo es de un año.", [nameof(Hasta)]);
    }
}
