// PARA USAR ESTE ARCHIVO
// Qué hace: patrón Result simple. Los errores esperados (validación, no existe, saldo, conflicto) se devuelven, no se lanzan.
// Dónde va: Application/Common/
// Depende de: nada.
// VA CONECTADO CON: Controllers/TransferenciasController.cs, que traduce cada TipoError a su código HTTP.

namespace Transferencias.Api.Application.Common;

// CAMBIA AQUÍ: si agregas un tipo de error, agrega también su código HTTP en el switch del controller.
public enum TipoError
{
    Validacion,        // 400
    NoEncontrado,      // 404
    Conflicto,         // 409
    SaldoInsuficiente  // 422
}

public sealed class Result<T>
{
    private Result(T? valor, TipoError? error, string? mensaje)
    {
        Valor = valor;
        Error = error;
        Mensaje = mensaje;
    }

    public T? Valor { get; }

    public TipoError? Error { get; }

    public string? Mensaje { get; }

    public bool EsExitoso => Error is null;

    public static Result<T> Exito(T valor) => new(valor, null, null);

    public static Result<T> Falla(TipoError error, string mensaje) => new(default, error, mensaje);
}
