// PARA USAR ESTE ARCHIVO
// Qué hace: la excepción que lanza el dominio cuando algo rompe una regla del negocio (saldo insuficiente, depósito
//           de apertura bajo el mínimo). No sabe de HTTP: la API la convierte en 422 (Api/Errores/ManejadorErrores.cs).
// Dónde va: Cuentas.Domain/Comun/

namespace Cuentas.Domain.Comun;

public class ReglaDeNegocioException(string mensaje) : Exception(mensaje);
