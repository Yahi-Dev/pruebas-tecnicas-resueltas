// PARA USAR ESTE ARCHIVO
// Qué hace: patrón Result. El servicio devuelve éxito o un Error en vez de lanzar excepciones para casos
//           esperados ("no existe", "duplicado"); el controller lo traduce a 404/409 con ProblemDetails.
// Dónde va: Application/Comun/
// Depende de: nada (se copia tal cual a cualquier proyecto).
// VA CONECTADO CON: Controllers/CuentasController.cs, método Problema().

using System.Diagnostics.CodeAnalysis;

namespace Cuentas.Api.Application.Comun;

// CAMBIA AQUÍ: agrega tipos si necesitas más códigos HTTP (ej. NoAutorizado → 403).
public enum TipoError
{
    Validacion,
    NoEncontrado,
    Conflicto
}

public sealed record Error(TipoError Tipo, string Codigo, string Mensaje);

public class Result
{
    protected Result(Error? error) => Error = error;

    public Error? Error { get; }

    // OJO: este atributo le dice al compilador que Error no es null cuando EsExitoso es false (sin warnings).
    [MemberNotNullWhen(false, nameof(Error))]
    public bool EsExitoso => Error is null;

    public static Result Exito() => new(null);

    // Permite escribir en el servicio: return ErroresCuenta.NoEncontrada(id);
    public static implicit operator Result(Error error) => new(error);
}

public sealed class Result<T> : Result
{
    private readonly T? _valor;

    private Result(T valor) : base(null) => _valor = valor;

    private Result(Error error) : base(error) { }

    public T Valor => EsExitoso
        ? _valor!
        : throw new InvalidOperationException("Un resultado fallido no tiene valor; revisa Error.");

    // Permiten escribir: return dto;  o  return ErroresCuenta.NoEncontrada(id);
    public static implicit operator Result<T>(T valor) => new(valor);

    public static implicit operator Result<T>(Error error) => new(error);
}
