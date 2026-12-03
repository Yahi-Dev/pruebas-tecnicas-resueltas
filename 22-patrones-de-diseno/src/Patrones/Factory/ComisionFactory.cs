// PARA USAR ESTE ARCHIVO
// Qué hace: FACTORY. El único lugar que decide qué estrategia de comisión le toca a cada tipo de cuenta. Quien la usa
//           pide "la comisión de esta cuenta" sin saber qué clase concreta hay detrás.
// Dónde va: Factory/
// Registrar: services.AddSingleton<ComisionFactory>(); (no guarda estado)
// VA CONECTADO CON: Strategy/Comisiones.cs (las clases que crea) y Servicios/ComisionService.cs (la usa).

using Patrones.Dominio;
using Patrones.Strategy;

namespace Patrones.Factory;

public class ComisionFactory
{
    // CAMBIA AQUÍ: un tipo de cuenta nuevo = una clase en Comisiones.cs + una línea en este switch.
    public IComisionStrategy Crear(TipoCuenta tipo) => tipo switch
    {
        TipoCuenta.Ahorro => new ComisionAhorro(),
        TipoCuenta.Corriente => new ComisionCorriente(),
        TipoCuenta.Nomina => new ComisionNomina(),
        // OJO: sin esta línea el compilador solo avisa (CS8524) y un valor que no está en el switch revienta con
        //      "Non-exhaustive switch expression failed to match its input", que no dice nada del negocio.
        _ => throw new NotSupportedException($"No hay regla de comisión para las cuentas de tipo {tipo}.")
    };

    public decimal CalcularComision(Cuenta cuenta) => Crear(cuenta.Tipo).CalcularComisionMensual(cuenta);
}
