// PARA USAR ESTE ARCHIVO
// Qué hace: builder de cuentas para los tests: trae valores válidos por defecto y cada test cambia solo lo que le importa.
// Dónde va: proyecto de tests, Ayudas/
// Uso: var origen = new CuentaBuilder().ConSaldo(1_000m).Construir();
// OJO: cada cuenta sale con un número distinto (contador) para no chocar con el índice único de NumeroCuenta.

using Transferencias.Api.Domain;

namespace Transferencias.Tests.Ayudas;

public class CuentaBuilder
{
    private static int _contador;

    private int _id;
    private string _numeroCuenta = (1_000_000_000 + Interlocked.Increment(ref _contador)).ToString();
    private string _titular = "Ana Perez";
    private string _email = "ana.perez@correo.com";
    private decimal _saldo = 1_000m;

    // Solo si el test necesita un Id fijo; si no, lo pone la base al guardar.
    public CuentaBuilder ConId(int id) { _id = id; return this; }
    public CuentaBuilder ConNumero(string numeroCuenta) { _numeroCuenta = numeroCuenta; return this; }
    public CuentaBuilder ConTitular(string titular) { _titular = titular; return this; }
    public CuentaBuilder ConEmail(string email) { _email = email; return this; }
    public CuentaBuilder ConSaldo(decimal saldo) { _saldo = saldo; return this; }

    public Cuenta Construir() => new()
    {
        Id = _id,
        NumeroCuenta = _numeroCuenta,
        Titular = _titular,
        Email = _email,
        Saldo = _saldo
    };
}
