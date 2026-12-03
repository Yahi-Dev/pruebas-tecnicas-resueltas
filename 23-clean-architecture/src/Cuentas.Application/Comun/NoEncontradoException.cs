// PARA USAR ESTE ARCHIVO
// Qué hace: la excepción de "no existe". La API la convierte en 404.
// Dónde va: Cuentas.Application/Comun/
// Por qué aquí y no en Domain: "no existe" es el resultado de una búsqueda del caso de uso, no una regla del negocio.

namespace Cuentas.Application.Comun;

public class NoEncontradoException(string mensaje) : Exception(mensaje);
