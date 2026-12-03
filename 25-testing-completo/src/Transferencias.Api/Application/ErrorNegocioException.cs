// PARA USAR ESTE ARCHIVO
// Qué hace: excepción de negocio con un Tipo (decide el status HTTP) y un Codigo estable para el front y los tests.
// Dónde va: Application/
// VA CONECTADO CON: Configuracion/ManejadorErrores.cs (Tipo -> 400, 404, 422 o 503 con ProblemDetails).

namespace Transferencias.Api.Application;

public enum TipoError
{
    Validacion,           // 400
    NoEncontrado,         // 404
    ReglaDeNegocio,       // 422
    ServicioNoDisponible  // 503
}

public class ErrorNegocioException(TipoError tipo, string codigo, string mensaje, Exception? causa = null)
    : Exception(mensaje, causa)
{
    public TipoError Tipo { get; } = tipo;
    public string Codigo { get; } = codigo;
}
