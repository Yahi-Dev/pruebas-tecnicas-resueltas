// PARA USAR ESTE ARCHIVO
// Qué hace: el "antes" de L. CuentaPlazoFijo hereda de Cuenta pero no puede cumplir Retirar y lanza NotSupportedException.
//           Quien recibe una Cuenta cree que puede retirar de cualquiera... y revienta en tiempo de ejecución.
// Dónde va: no se copia; es el ejemplo de lo que NO hay que hacer.
// Depende de: nada.
// VA CONECTADO CON: Despues.cs de esta misma carpeta (la versión corregida).

namespace Solid.L.Antes;

public class Cuenta
{
    public Cuenta(string numero, decimal saldoInicial)
    {
        Numero = numero;
        Saldo = saldoInicial;
    }

    public string Numero { get; }
    public decimal Saldo { get; protected set; }

    public virtual void Retirar(decimal monto)
    {
        if (monto <= 0)
            throw new ArgumentOutOfRangeException(nameof(monto), "El monto debe ser mayor que cero.");
        if (monto > Saldo)
            throw new InvalidOperationException($"Fondos insuficientes en la cuenta {Numero}.");

        Saldo -= monto;
    }
}

public class CuentaAhorro : Cuenta
{
    public CuentaAhorro(string numero, decimal saldoInicial) : base(numero, saldoInicial) { }
}

public class CuentaPlazoFijo : Cuenta
{
    public CuentaPlazoFijo(string numero, decimal saldoInicial, DateTime fechaVencimientoUtc)
        : base(numero, saldoInicial) => FechaVencimientoUtc = fechaVencimientoUtc;

    public DateTime FechaVencimientoUtc { get; }

    // OJO: aquí se rompe L. La clase base promete "puedes retirar" y la hija responde "no".
    public override void Retirar(decimal monto) =>
        throw new NotSupportedException("Un certificado a plazo fijo no permite retiros antes del vencimiento.");
}

public class CobroComisionService
{
    // Confía en la clase base: si en la lista viene una CuentaPlazoFijo, explota a mitad del proceso
    // (a las primeras cuentas ya se les cobró y a las demás no).
    public void CobrarComision(IEnumerable<Cuenta> cuentas, decimal comision)
    {
        foreach (var cuenta in cuentas)
        {
            // OJO: el "parche" típico es: if (cuenta is CuentaPlazoFijo) continue;
            // Preguntar por el tipo concreto es la señal clásica de que se está violando L.
            cuenta.Retirar(comision);
        }
    }
}
