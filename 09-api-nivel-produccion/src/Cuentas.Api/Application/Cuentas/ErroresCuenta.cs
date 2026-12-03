using Cuentas.Api.Application.Comun;

namespace Cuentas.Api.Application.Cuentas;

// Errores de negocio de cuentas en un solo lugar. El "codigo" viaja en el ProblemDetails para que el front lo use.
public static class ErroresCuenta
{
    public static Error NoEncontrada(int id) =>
        new(TipoError.NoEncontrado, "cuenta.no_encontrada", $"No existe una cuenta con id {id}.");

    public static Error NumeroDuplicado(string numeroCuenta) =>
        new(TipoError.Conflicto, "cuenta.numero_duplicado", $"Ya existe una cuenta con el número {numeroCuenta}.");
}
