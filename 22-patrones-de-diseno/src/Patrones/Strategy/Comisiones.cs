// PARA USAR ESTE ARCHIVO
// Qué hace: STRATEGY. Cada tipo de cuenta calcula su comisión mensual a su manera, detrás de la misma interfaz.
//           Quien cobra solo llama a CalcularComisionMensual(cuenta): no hay un if por tipo de cuenta regado por el código.
// Dónde va: Strategy/ (en una API, Application/ o Domain/).
// No se registran en DI: las crea ComisionFactory.
// VA CONECTADO CON: Factory/ComisionFactory.cs (elige la estrategia según el tipo).

using Patrones.Dominio;

namespace Patrones.Strategy;

public interface IComisionStrategy
{
    decimal CalcularComisionMensual(Cuenta cuenta);
}

// Ahorro: cargo por saldo mínimo si el saldo está por debajo de 5,000.
public class ComisionAhorro : IComisionStrategy
{
    // CAMBIA AQUÍ: el saldo mínimo y el cargo.
    public const decimal SaldoMinimo = 5_000m;
    public const decimal Cargo = 150m;

    public decimal CalcularComisionMensual(Cuenta cuenta) => cuenta.Saldo < SaldoMinimo ? Cargo : 0m;
}

// Corriente: cargo fijo por manejo, exonerado si el saldo es de 50,000 o más.
public class ComisionCorriente : IComisionStrategy
{
    public const decimal SaldoExoneracion = 50_000m;
    public const decimal Cargo = 350m;

    public decimal CalcularComisionMensual(Cuenta cuenta) => cuenta.Saldo >= SaldoExoneracion ? 0m : Cargo;
}

// Nómina: sin comisión.
public class ComisionNomina : IComisionStrategy
{
    public decimal CalcularComisionMensual(Cuenta cuenta) => 0m;
}
