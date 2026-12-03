// PARA USAR ESTE ARCHIVO
// Qué hace: cuota fija (sistema francés) y tabla de amortización en decimal, con redondeo a centavos
//           "como en el banco" (AwayFromZero) y la última cuota ajustada para que el balance termine en 0.
// Dónde va: cualquier proyecto (Domain/ o Application/Prestamos/); no usa paquetes.
// Depende de: ResultadoPrestamo.cs (records CuotaAmortizacion y ResultadoPrestamo).
// Registrar: nada; es una clase estática. Uso: CalculadoraPrestamo.Calcular(100_000m, 12m, 12).
// VA CONECTADO CON: tests/Prestamos.Tests y el endpoint de Minimal API del README.

namespace Prestamos;

public static class CalculadoraPrestamo
{
    // CAMBIA AQUÍ: los límites que pida el enunciado o la política del banco.
    public const int PlazoMaximoMeses = 360;
    public const decimal TasaAnualMaxima = 100m;

    // Devuelve un error por campo (vacío si todo está bien). Sirve tal cual para Results.ValidationProblem(...).
    public static Dictionary<string, string[]> Validar(decimal monto, decimal tasaAnual, int plazoMeses)
    {
        var errores = new Dictionary<string, string[]>();
        if (monto <= 0)
            errores["monto"] = ["El monto debe ser mayor que cero."];
        if (tasaAnual < 0 || tasaAnual > TasaAnualMaxima)
            errores["tasaAnual"] = [$"La tasa anual debe estar entre 0 y {TasaAnualMaxima} (por ciento)."];
        if (plazoMeses < 1 || plazoMeses > PlazoMaximoMeses)
            errores["plazoMeses"] = [$"El plazo debe estar entre 1 y {PlazoMaximoMeses} meses."];
        return errores;
    }

    // Cuota = P · i / (1 − (1 + i)^−n), con i = tasa anual / 12 / 100. Redondeada a centavos.
    public static decimal CalcularCuota(decimal monto, decimal tasaAnual, int plazoMeses)
    {
        LanzarSiNoEsValido(monto, tasaAnual, plazoMeses);

        // OJO: con tasa 0 la fórmula divide entre 0 (1 − 1^−n = 0): la cuota es simplemente monto / plazo.
        if (tasaAnual == 0)
            return Redondear(monto / plazoMeses);

        var i = TasaMensual(tasaAnual);
        // (1 + i)^−n = 1 / (1 + i)^n
        return Redondear(monto * i / (1 - 1 / Potencia(1 + i, plazoMeses)));
    }

    public static ResultadoPrestamo Calcular(decimal monto, decimal tasaAnual, int plazoMeses, DateOnly? fechaInicio = null)
    {
        // PASO 1: validar y calcular la cuota fija.
        var cuota = CalcularCuota(monto, tasaAnual, plazoMeses);
        var i = TasaMensual(tasaAnual);

        // PASO 2: mes a mes: interés sobre el balance, el resto de la cuota baja el capital.
        var tabla = new List<CuotaAmortizacion>(plazoMeses);
        var balance = monto;
        for (var numero = 1; numero <= plazoMeses; numero++)
        {
            var interes = Redondear(balance * i);

            // PASO 3: la última cuota paga exactamente lo que queda: absorbe los centavos de todos los redondeos.
            // OJO: con montos muy chicos y plazos largos, la cuota redondeada hacia arriba puede saldar antes del
            //      último mes; ahí también se cierra (sin esto el balance quedaría negativo).
            var esUltima = numero == plazoMeses || cuota - interes >= balance;
            var capital = esUltima ? balance : cuota - interes;
            balance -= capital;

            // OJO: la fecha se calcula desde la de inicio (inicio + n meses) y no desde la cuota anterior;
            //      encadenando, un día 31 pasa a 28 en febrero y se queda en 28 para siempre.
            tabla.Add(new CuotaAmortizacion(numero, fechaInicio?.AddMonths(numero), capital + interes, interes, capital, balance));

            if (esUltima)
                break;
        }

        // PASO 4: totales. Lo pagado es la suma real de las cuotas (incluida la última, que puede ser distinta).
        var totalIntereses = tabla.Sum(c => c.Interes);
        return new ResultadoPrestamo(monto, tasaAnual, plazoMeses, cuota, tabla, totalIntereses, tabla.Sum(c => c.Cuota));
    }

    // Redondeo a centavos "como en el banco": 2.345 -> 2.35.
    // OJO: Math.Round(2.345m, 2) da 2.34: por defecto .NET usa el redondeo bancario (MidpointRounding.ToEven),
    //      que en el punto medio va al par más cercano. En dinero casi siempre piden AwayFromZero.
    public static decimal Redondear(decimal valor) => Math.Round(valor, 2, MidpointRounding.AwayFromZero);

    // Math.Pow solo existe para double y pasar por double mete errores binarios que pueden mover un centavo.
    // decimal no trae potencia, así que se multiplica n veces: con n <= 360 es instantáneo, y como decimal trabaja en
    // base 10 con 28 dígitos, el error queda muy por debajo del centavo.
    public static decimal Potencia(decimal baseNumero, int exponente)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(exponente);

        var resultado = 1m;
        for (var vez = 0; vez < exponente; vez++)
            resultado *= baseNumero;
        return resultado;
    }

    // 12 % anual -> 0.01 mensual.
    private static decimal TasaMensual(decimal tasaAnual) => tasaAnual / 12m / 100m;

    private static void LanzarSiNoEsValido(decimal monto, decimal tasaAnual, int plazoMeses)
    {
        var errores = Validar(monto, tasaAnual, plazoMeses);
        if (errores.Count == 0)
            return;

        // Se informa el primer error; para mostrarlos todos (por ejemplo en una API) usa Validar(...).
        var (campo, mensajes) = errores.First();
        throw new ArgumentOutOfRangeException(campo, mensajes[0]);
    }
}
