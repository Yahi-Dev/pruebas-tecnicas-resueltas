// PARA USAR ESTE ARCHIVO
// Qué hace: el "después" de O. Cada tipo de cuenta tiene su propio calculador (ICalculadorComision) y
//           ComisionService elige el correcto con un diccionario, sin switch.
//           Tipo nuevo = clase nueva + una línea de registro. ComisionService no se toca.
// Dónde va: Application/Comisiones/ (interfaz, calculadores y servicio).
// Depende de: nada externo.
// Registrar: builder.Services.AddScoped<ICalculadorComision, ComisionAhorro>();
//            builder.Services.AddScoped<ICalculadorComision, ComisionCorriente>();
//            builder.Services.AddScoped<ICalculadorComision, ComisionNomina>();
//            builder.Services.AddScoped<ComisionService>();

namespace Solid.O.Despues;

// OJO: el tipo es string (no enum) para poder agregar tipos nuevos sin modificar ningún archivo existente.
public record Cuenta(string Numero, string Tipo, decimal Saldo);

public interface ICalculadorComision
{
    // La "llave" con la que ComisionService elige este calculador.
    string TipoCuenta { get; }

    decimal Calcular(Cuenta cuenta);
}

public class ComisionAhorro : ICalculadorComision
{
    public string TipoCuenta => "Ahorro";

    // CAMBIA AQUÍ: montos de ejemplo en RD$ (100 si el saldo está por debajo del mínimo de 5,000).
    public decimal Calcular(Cuenta cuenta) => cuenta.Saldo < 5_000m ? 100m : 0m;
}

public class ComisionCorriente : ICalculadorComision
{
    public string TipoCuenta => "Corriente";

    public decimal Calcular(Cuenta cuenta) => 250m;
}

public class ComisionNomina : ICalculadorComision
{
    public string TipoCuenta => "Nomina";

    public decimal Calcular(Cuenta cuenta) => 0m;
}

public class ComisionService
{
    private readonly Dictionary<string, ICalculadorComision> _calculadores;

    // SIN ESTO NO FUNCIONA: registra cada calculador con AddScoped<ICalculadorComision, ...>().
    // El contenedor junta todos los registros de la misma interfaz y los entrega aquí como IEnumerable.
    // Si falta uno, ese tipo lanza NotSupportedException ("No hay calculador de comisión...").
    public ComisionService(IEnumerable<ICalculadorComision> calculadores)
    {
        // OJO: si dos calculadores usan el mismo TipoCuenta, ToDictionary lanza
        // "An item with the same key has already been added".
        _calculadores = calculadores.ToDictionary(c => c.TipoCuenta, StringComparer.OrdinalIgnoreCase);
    }

    public decimal CalcularComisionMensual(Cuenta cuenta)
    {
        if (!_calculadores.TryGetValue(cuenta.Tipo, out var calculador))
            throw new NotSupportedException($"No hay calculador de comisión para el tipo '{cuenta.Tipo}'.");

        return calculador.Calcular(cuenta);
    }
}
