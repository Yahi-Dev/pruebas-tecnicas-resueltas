// PARA USAR ESTE ARCHIVO
// Qué hace: las piezas comunes de CQRS: las interfaces que separan Commands (cambian datos) de Queries (solo leen)
//           y las dos excepciones de negocio que el manejador de errores convierte en 404 y 422.
// Dónde va: Comun/ (en Clean Architecture, en la capa Application).
// Depende de: MediatR 12.5.0. OJO: desde la 13.0 MediatR pide licencia comercial; la 12.5.0 es la última gratis.

using MediatR;

namespace Cuentas.Api.Comun;

// Un Command cambia el estado (abrir, depositar, retirar). Devuelve lo mínimo: el id o el estado nuevo.
public interface ICommand<out TRespuesta> : IRequest<TRespuesta>;

// Una Query solo lee: nunca llama a SaveChanges y hace Select directo al DTO (o AsNoTracking si trae entidades).
// Puede devolver la forma exacta que pide la pantalla, distinta de la tabla.
public interface IQuery<out TRespuesta> : IRequest<TRespuesta>;

// VA CONECTADO CON: ManejadorErrores.cs (404).
public class NoEncontradoException(string mensaje) : Exception(mensaje);

// Regla de negocio que depende del estado actual (por ejemplo, el saldo). VA CONECTADO CON: ManejadorErrores.cs (422).
public class ReglaDeNegocioException(string mensaje) : Exception(mensaje);
