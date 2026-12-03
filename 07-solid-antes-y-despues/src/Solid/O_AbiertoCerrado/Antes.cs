// PARA USAR ESTE ARCHIVO
// Qué hace: el "antes" de O. La comisión mensual se calcula con un switch por tipo de cuenta.
// Dónde va: no se copia; es el ejemplo de lo que NO hay que hacer.
// Depende de: nada.
// VA CONECTADO CON: Despues.cs de esta misma carpeta (la versión corregida).

namespace Solid.O.Antes;

public enum TipoCuenta
{
    Ahorro,
    Corriente,
    Nomina
}

public record Cuenta(string Numero, TipoCuenta Tipo, decimal Saldo);

public class ComisionService
{
    // OJO: cada tipo nuevo (ej. Empresarial) obliga a abrir este método y el enum, tocar código que ya
    // funcionaba y volver a probar TODOS los casos. Este switch además suele repetirse en otras clases.
    public decimal CalcularComisionMensual(Cuenta cuenta)
    {
        switch (cuenta.Tipo)
        {
            case TipoCuenta.Ahorro:
                return cuenta.Saldo < 5_000m ? 100m : 0m;
            case TipoCuenta.Corriente:
                return 250m;
            case TipoCuenta.Nomina:
                return 0m;
            default:
                throw new NotSupportedException($"Tipo de cuenta no soportado: {cuenta.Tipo}");
        }
    }
}
