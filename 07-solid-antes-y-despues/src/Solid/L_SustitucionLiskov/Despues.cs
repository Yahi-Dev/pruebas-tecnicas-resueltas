// PARA USAR ESTE ARCHIVO
// Qué hace: el "después" de L. Cuenta tiene solo lo que TODAS las cuentas cumplen. Retirar es un rol aparte
//           (ICuentaConRetiro) que implementan solo las cuentas que de verdad lo permiten.
//           CuentaPlazoFijo ya no promete algo que no cumple: el compilador impide pedirle un retiro.
// Dónde va: Domain/Cuentas/ (clases e interfaz) y Application/ (CobroComisionService).
// Depende de: nada.

namespace Solid.L.Despues;

// Lo común a TODAS las cuentas: número y saldo.
public abstract class Cuenta
{
    protected Cuenta(string numero, decimal saldoInicial)
    {
        Numero = numero;
        Saldo = saldoInicial;
    }

    public string Numero { get; }
    public decimal Saldo { get; protected set; }

    protected static void ValidarMonto(decimal monto)
    {
        if (monto <= 0)
            throw new ArgumentOutOfRangeException(nameof(monto), "El monto debe ser mayor que cero.");
    }
}

// El contrato que TODA cuenta con retiro debe respetar (esto es lo que L protege):
// - monto <= 0                      -> ArgumentOutOfRangeException
// - el dinero disponible no alcanza -> InvalidOperationException y el saldo NO cambia
// - alcanza                         -> el saldo baja exactamente en el monto
// VA CONECTADO CON: tests/Solid.Tests/L_SustitucionLiskovTests.cs (las mismas pruebas para cada cuenta).
public interface ICuentaConRetiro
{
    string Numero { get; }
    decimal Saldo { get; }

    void Retirar(decimal monto);
}

public class CuentaAhorro : Cuenta, ICuentaConRetiro
{
    public CuentaAhorro(string numero, decimal saldoInicial) : base(numero, saldoInicial) { }

    public void Retirar(decimal monto)
    {
        ValidarMonto(monto);
        if (monto > Saldo)
            throw new InvalidOperationException($"Fondos insuficientes en la cuenta {Numero}.");

        Saldo -= monto;
    }
}

public class CuentaCorriente : Cuenta, ICuentaConRetiro
{
    public CuentaCorriente(string numero, decimal saldoInicial, decimal limiteSobregiro)
        : base(numero, saldoInicial) => LimiteSobregiro = limiteSobregiro;

    public decimal LimiteSobregiro { get; }

    // Permite sobregiro, pero cumple el MISMO contrato: si no alcanza (saldo + sobregiro) lanza la misma excepción.
    // OJO: sustituible no significa idéntica; significa que no sorprende a quien la usa como ICuentaConRetiro.
    public void Retirar(decimal monto)
    {
        ValidarMonto(monto);
        if (monto > Saldo + LimiteSobregiro)
            throw new InvalidOperationException($"Fondos insuficientes en la cuenta {Numero}.");

        Saldo -= monto;
    }
}

// No implementa ICuentaConRetiro: nadie le puede pedir un retiro (antes eso explotaba en ejecución).
public class CuentaPlazoFijo : Cuenta
{
    public CuentaPlazoFijo(string numero, decimal saldoInicial, DateTime fechaVencimientoUtc)
        : base(numero, saldoInicial) => FechaVencimientoUtc = fechaVencimientoUtc;

    public DateTime FechaVencimientoUtc { get; }
}

public class CobroComisionService
{
    // Pide ICuentaConRetiro: solo entran cuentas que permiten retiro, sin preguntar por el tipo concreto.
    public void CobrarComision(IEnumerable<ICuentaConRetiro> cuentas, decimal comision)
    {
        foreach (var cuenta in cuentas)
            cuenta.Retirar(comision);
    }
}
