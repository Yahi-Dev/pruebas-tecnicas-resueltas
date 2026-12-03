// PARA USAR ESTE ARCHIVO
// Qué hace: métodos de ayuda que arman DTOs y registros con valores válidos por defecto (en vez de AutoFixture o Bogus).
// Dónde va: proyecto de tests, Ayudas/
// Uso: DatosDePrueba.Transferencia(origen.Id, destino.Id, 300m)

using Transferencias.Api.Application;
using Transferencias.Api.Domain;

namespace Transferencias.Tests.Ayudas;

public static class DatosDePrueba
{
    public static CrearTransferenciaDto Transferencia(int origenId, int destinoId, decimal monto, string concepto = "Pago de prueba") =>
        new(origenId, destinoId, monto, concepto);

    public static CrearCuentaDto CuentaNueva(
        string numeroCuenta = "2000000001",
        string titular = "Carlos Diaz",
        string email = "carlos.diaz@correo.com",
        decimal saldoInicial = 500m) =>
        new(numeroCuenta, titular, email, saldoInicial);

    // Una transferencia que ya estaba hecha (para llenar el historial del día en los tests del límite diario).
    public static Transferencia TransferenciaHecha(int origenId, int destinoId, decimal monto, DateTime fechaUtc) => new()
    {
        CuentaOrigenId = origenId,
        CuentaDestinoId = destinoId,
        Monto = monto,
        Concepto = "Transferencia anterior",
        FechaUtc = fechaUtc
    };
}
