// PARA USAR ESTE ARCHIVO
// Qué hace: validación propia con DataAnnotations: la fecha de nacimiento tiene que dar una edad mínima (18 por defecto).
// Dónde va: Validaciones/
// Se usa así: [MayorDeEdad] o [MayorDeEdad(21)] sobre una propiedad DateTime o DateTime? del ViewModel.
// OJO: valida solo en el servidor (ModelState.IsValid). Para que también valide en el navegador hay que implementar
//      IClientModelValidator y un adaptador de jQuery Validation; con [Required] y [RegularExpression] eso ya viene hecho.

using System.ComponentModel.DataAnnotations;

namespace ClientesMvc.Validaciones;

[AttributeUsage(AttributeTargets.Property)]
public sealed class MayorDeEdadAttribute : ValidationAttribute
{
    public MayorDeEdadAttribute(int edadMinima = 18)
    {
        EdadMinima = edadMinima;
        ErrorMessage = "El cliente debe tener al menos {1} años.";
    }

    public int EdadMinima { get; }

    // OJO: null = válido. Que el campo sea obligatorio lo decide [Required], no esta regla.
    public override bool IsValid(object? value)
    {
        if (value is not DateTime fechaNacimiento)
            return value is null;

        var hoy = DateTime.Today;
        // CAMBIA AQUÍ: si necesitas fechas futuras inválidas con otro mensaje, sepáralo en otra regla.
        return fechaNacimiento.Date <= hoy.AddYears(-EdadMinima);
    }

    // {0} = nombre del campo, {1} = edad mínima.
    public override string FormatErrorMessage(string name) => string.Format(ErrorMessageString, name, EdadMinima);
}
