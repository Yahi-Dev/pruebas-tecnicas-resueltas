// PARA USAR ESTE ARCHIVO
// Qué hace: demo en consola: imprime la cuota y la tabla de amortización. Sin argumentos usa el valor de control
//           (100,000 al 12 % a 12 meses, desembolso 2026-01-10); con argumentos: monto tasa plazo [fechaInicio].
// Dónde va: src/Prestamos.Demo/Program.cs (top-level statements).
// Depende de: la librería Prestamos (ProjectReference en el .csproj).
// Uso: dotnet run --project src/Prestamos.Demo -- 850000 14.5 60 2026-02-15

using System.Globalization;
using Prestamos;

// OJO: sin UTF-8 la consola de Windows muestra mal las tildes; sin InvariantCulture, en una PC en español
//      "14.5" se lee como 145 (el punto es separador de miles) y los montos salen con otro formato.
Console.OutputEncoding = System.Text.Encoding.UTF8;
var cultura = CultureInfo.InvariantCulture;

// PASO 1: leer los datos (o usar el valor de control).
var monto = args.Length > 0 ? decimal.Parse(args[0], cultura) : 100_000m;
var tasaAnual = args.Length > 1 ? decimal.Parse(args[1], cultura) : 12m;
var plazo = args.Length > 2 ? int.Parse(args[2], cultura) : 12;
DateOnly? inicio = args.Length > 3 ? DateOnly.ParseExact(args[3], "yyyy-MM-dd", cultura) : args.Length == 0 ? new DateOnly(2026, 1, 10) : null;

// PASO 2: validar antes de calcular (muestra todos los errores juntos).
var errores = CalculadoraPrestamo.Validar(monto, tasaAnual, plazo);
if (errores.Count > 0)
{
    foreach (var (campo, mensajes) in errores)
        Console.WriteLine($"{campo}: {string.Join(" ", mensajes)}");
    return 1;
}

// PASO 3: calcular e imprimir.
var resultado = CalculadoraPrestamo.Calcular(monto, tasaAnual, plazo, inicio);
string Dinero(decimal valor) => valor.ToString("N2", cultura);

Console.WriteLine($"Préstamo de {Dinero(monto)} al {tasaAnual.ToString(cultura)} % anual a {plazo} meses" +
                  (inicio is null ? string.Empty : $" (desembolso {inicio:yyyy-MM-dd})"));
Console.WriteLine($"Cuota mensual: {Dinero(resultado.CuotaMensual)}");
Console.WriteLine();
Console.WriteLine($"{"#",4}  {"Fecha",-10}  {"Cuota",14}  {"Interés",14}  {"Capital",14}  {"Balance",16}");
foreach (var fila in resultado.Tabla)
    Console.WriteLine($"{fila.Numero,4}  {fila.FechaPago?.ToString("yyyy-MM-dd", cultura) ?? "-",-10}  {Dinero(fila.Cuota),14}  " +
                      $"{Dinero(fila.Interes),14}  {Dinero(fila.Capital),14}  {Dinero(fila.Balance),16}");
Console.WriteLine();
Console.WriteLine($"Total intereses: {Dinero(resultado.TotalIntereses)} | Total pagado: {Dinero(resultado.TotalPagado)}");
return 0;
