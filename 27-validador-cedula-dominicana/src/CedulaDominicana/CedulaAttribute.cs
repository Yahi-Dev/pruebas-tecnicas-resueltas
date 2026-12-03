// PARA USAR ESTE ARCHIVO
// Qué hace: atributo [Cedula] para DTOs y modelos de ASP.NET Core / MVC. Con [ApiController] la API responde
//           400 sola con el motivo ("La cédula debe tener 11 dígitos y tiene 10.") en errors.cedula.
// Dónde va: junto a ValidadorCedula.cs (o en Application/Comun/ de tu API).
// Depende de: ValidadorCedula. System.ComponentModel.DataAnnotations ya viene en .NET (sin paquetes).
// Uso: [Required(ErrorMessage = "La cédula es obligatoria.")] [Cedula] public string Cedula { get; set; } = "";

using System.ComponentModel.DataAnnotations;

namespace CedulaDominicana;

[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter)]
public sealed class CedulaAttribute : ValidationAttribute
{
    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        string[]? miembros = validationContext.MemberName is null ? null : [validationContext.MemberName];

        // OJO: null o vacío se deja pasar a propósito; si el campo es obligatorio, ponle también [Required].
        //      Así sirve igual para una cédula opcional (por ejemplo, la del garante).
        if (value is null || value is string vacia && string.IsNullOrWhiteSpace(vacia))
            return ValidationResult.Success;

        // OJO: la cédula va en string, nunca en long o decimal: se pierden los ceros de adelante (001...).
        if (value is not string texto)
            return new ValidationResult("La cédula debe ser texto, no un número.", miembros);

        var resultado = ValidadorCedula.Validar(texto);
        if (resultado.EsValida)
            return ValidationResult.Success;

        // Si escribieron [Cedula(ErrorMessage = "...")] se usa ese texto; si no, el motivo exacto del validador.
        var mensaje = ErrorMessage is null ? resultado.Mensaje : FormatErrorMessage(validationContext.DisplayName);
        return new ValidationResult(mensaje, miembros);
    }
}
