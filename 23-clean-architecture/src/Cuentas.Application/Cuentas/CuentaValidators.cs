// PARA USAR ESTE ARCHIVO
// Qué hace: validación de FORMATO de lo que entra: obligatorio, largo, enum válido, monto positivo, 2 decimales.
//           Corre antes de tocar la base y devuelve un error por campo (400).
// Dónde va: Cuentas.Application/Cuentas/, junto al caso de uso.
// Por qué aquí y no en el controller: si mañana el caso de uso se llama desde un job o una cola, se valida igual.
// OJO: las reglas de NEGOCIO (mínimo de apertura, saldo suficiente) no van aquí: van en Cuenta (Domain) y dan 422.
// Registrar: AddValidatorsFromAssemblyContaining<AbrirCuentaValidator>() en DependencyInjection.cs de esta capa.

using FluentValidation;

namespace Cuentas.Application.Cuentas;

public class AbrirCuentaValidator : AbstractValidator<AbrirCuentaDto>
{
    public AbrirCuentaValidator()
    {
        RuleFor(x => x.Titular).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Tipo).IsInEnum();
        RuleFor(x => x.DepositoInicial)
            .GreaterThan(0)
            .PrecisionScale(18, 2, ignoreTrailingZeros: true).WithMessage("El depósito inicial admite como máximo 2 decimales.");
    }
}

public class OperacionValidator : AbstractValidator<OperacionDto>
{
    public OperacionValidator()
    {
        RuleFor(x => x.Monto)
            .GreaterThan(0)
            .PrecisionScale(18, 2, ignoreTrailingZeros: true).WithMessage("El monto admite como máximo 2 decimales.");
        RuleFor(x => x.Descripcion).MaximumLength(200);
    }
}
