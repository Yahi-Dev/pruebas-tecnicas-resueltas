// PARA USAR ESTE ARCHIVO
// Qué hace: excepción propia para cualquier falla al llamar la API externa. Lleva el código HTTP que verá nuestro
//           cliente: 502 (respondió mal o no se pudo conectar), 503 (circuito abierto) o 504 (no respondió a tiempo).
// Dónde va: ApiExterna/
// VA CONECTADO CON: Errores/ApiExternaExceptionHandler.cs, que la convierte en ProblemDetails.

namespace TasasCambio.Api.ApiExterna;

public sealed class ApiExternaException : Exception
{
    public ApiExternaException(int statusCode, string mensaje, Exception? interna = null)
        : base(mensaje, interna)
    {
        StatusCode = statusCode;
    }

    public int StatusCode { get; }
}
