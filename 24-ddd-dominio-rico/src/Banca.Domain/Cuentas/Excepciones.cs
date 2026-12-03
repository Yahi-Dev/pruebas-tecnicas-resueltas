// PARA USAR ESTE ARCHIVO
// Qué hace: las reglas de Cuenta que tienen nombre propio. Cada una lleva su Codigo, que la API devuelve en el 422.
// Dónde va: Domain/Cuentas/, junto a la entidad que las lanza.

using Banca.Domain.Comun;

namespace Banca.Domain.Cuentas;

public sealed class SaldoInsuficienteException(string numero, Dinero disponible, Dinero solicitado)
    : ExcepcionDeDominio($"Saldo insuficiente en la cuenta {numero}. Disponible: {disponible}, solicitado: {solicitado}.",
        "saldo-insuficiente")
{
    // Datos para quien la atrape, por ejemplo para ofrecer retirar lo disponible.
    public Dinero Disponible { get; } = disponible;
    public Dinero Solicitado { get; } = solicitado;
}

public sealed class CuentaBloqueadaException(string numero)
    : ExcepcionDeDominio($"La cuenta {numero} está bloqueada y no puede mover dinero.", "cuenta-bloqueada");
