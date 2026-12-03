// PARA USAR ESTE ARCHIVO
// Qué hace: patrón Result. El servicio devuelve éxito o un Error (validación, no encontrado, conflicto)
//           en vez de lanzar excepciones para errores esperados.
// Dónde va: src/Application/Common/
// Depende de: nada.
// Registrar: nada. El controller lo traduce a HTTP con Api/Common/ResultExtensions.cs.

namespace Application.Common;

public enum TipoError
{
    Validacion,     // -> 400
    NoEncontrado,   // -> 404
    Conflicto       // -> 409
}

public sealed record Error(TipoError Tipo, string Mensaje, IDictionary<string, string[]>? Detalles = null)
{
    public static Error NoEncontrado(string mensaje) => new(TipoError.NoEncontrado, mensaje);

    public static Error Conflicto(string mensaje) => new(TipoError.Conflicto, mensaje);

    // Detalles = { "Nombre": ["El nombre es obligatorio."] } -> así lo espera ValidationProblemDetails.
    public static Error Validacion(IDictionary<string, string[]> detalles) =>
        new(TipoError.Validacion, "Uno o más datos no son válidos.", detalles);
}

public class Result
{
    protected Result(bool esExito, Error? error)
    {
        EsExito = esExito;
        Error = error;
    }

    public bool EsExito { get; }

    public Error? Error { get; }

    public static Result Ok() => new(true, null);

    public static Result Falla(Error error) => new(false, error);

    public static Result<T> Ok<T>(T valor) => new(valor, true, null);

    public static Result<T> Falla<T>(Error error) => new(default, false, error);

    // OJO: esta conversión permite escribir "return Error.NoEncontrado(...)" en un método que devuelve Result.
    public static implicit operator Result(Error error) => Falla(error);
}

public sealed class Result<T> : Result
{
    internal Result(T? valor, bool esExito, Error? error) : base(esExito, error)
    {
        Valor = valor;
    }

    public T? Valor { get; }

    // OJO: gracias a estas dos conversiones el servicio puede hacer "return dto;" o "return Error.Conflicto(...);".
    public static implicit operator Result<T>(T valor) => Ok(valor);

    public static implicit operator Result<T>(Error error) => Falla<T>(error);
}
