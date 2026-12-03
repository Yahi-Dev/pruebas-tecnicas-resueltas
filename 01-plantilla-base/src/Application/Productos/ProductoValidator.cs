// PARA USAR ESTE ARCHIVO
// Qué hace: reglas de validación con FluentValidation para crear y actualizar.
// Dónde va: src/Application/Productos/
// Depende de: ProductoDtos.cs y el paquete FluentValidation.
// Registrar: nada por entidad. Program.cs ya tiene AddValidatorsFromAssemblyContaining<CrearProductoValidator>(),
//            que registra TODOS los validadores de este proyecto.

using FluentValidation;

namespace Application.Productos;

public class CrearProductoValidator : AbstractValidator<CrearProductoDto>
{
    public CrearProductoValidator()
    {
        // CAMBIA AQUÍ: una regla por campo. Los mensajes salen tal cual en el JSON de error (400).
        RuleFor(x => x.Nombre)
            .NotEmpty().WithMessage("El nombre es obligatorio.")
            .MaximumLength(100).WithMessage("El nombre no puede pasar de 100 caracteres.");

        RuleFor(x => x.Descripcion)
            .MaximumLength(500).WithMessage("La descripción no puede pasar de 500 caracteres.");

        RuleFor(x => x.Precio)
            .GreaterThan(0).WithMessage("El precio debe ser mayor que cero.");

        RuleFor(x => x.Stock)
            .GreaterThanOrEqualTo(0).WithMessage("El stock no puede ser negativo.");
    }
}

public class ActualizarProductoValidator : AbstractValidator<ActualizarProductoDto>
{
    public ActualizarProductoValidator()
    {
        // OJO: si las reglas son iguales a las de crear, mantenlas sincronizadas (o crea un validador base).
        RuleFor(x => x.Nombre)
            .NotEmpty().WithMessage("El nombre es obligatorio.")
            .MaximumLength(100).WithMessage("El nombre no puede pasar de 100 caracteres.");

        RuleFor(x => x.Descripcion)
            .MaximumLength(500).WithMessage("La descripción no puede pasar de 500 caracteres.");

        RuleFor(x => x.Precio)
            .GreaterThan(0).WithMessage("El precio debe ser mayor que cero.");

        RuleFor(x => x.Stock)
            .GreaterThanOrEqualTo(0).WithMessage("El stock no puede ser negativo.");
    }
}
