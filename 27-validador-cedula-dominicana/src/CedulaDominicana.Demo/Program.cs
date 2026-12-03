// PARA USAR ESTE ARCHIVO
// Qué hace: demo en consola. Con argumentos valida esas cédulas; sin argumentos muestra ejemplos de cada caso.
// Dónde va: src/CedulaDominicana.Demo/Program.cs (top-level statements).
// Depende de: la librería CedulaDominicana (ProjectReference en el .csproj).
// Uso: dotnet run --project src/CedulaDominicana.Demo -- 001-1234567-3 00112345674

using CedulaDominicana;

// OJO: sin UTF-8 la consola de Windows muestra mal las tildes ("cÃ©dula").
Console.OutputEncoding = System.Text.Encoding.UTF8;

// Números de ejemplo que cumplen o no el algoritmo; no son de personas reales.
string[] cedulas = args.Length > 0
    ? args
    : ["001-1234567-3", "00112345673", "  402-1234567-8  ", "001-1234567-4", "0011234567", "001-12A4567-3", "0011-234567-3", ""];

foreach (var cedula in cedulas)
{
    var resultado = ValidadorCedula.Validar(cedula);
    var formateada = resultado.EsValida ? $" -> {ValidadorCedula.Formatear(cedula)}" : string.Empty;
    Console.WriteLine($"\"{cedula}\": {(resultado.EsValida ? "VÁLIDA" : "NO VÁLIDA")} ({resultado.Motivo}) {resultado.Mensaje}{formateada}");
}

// El paso a paso del ejemplo del README.
Console.WriteLine();
Console.WriteLine($"Dígito verificador de 0011234567: {ValidadorCedula.CalcularDigitoVerificador("0011234567")}");

// Código de salida 0 si todas son válidas, 1 si alguna no (útil en un script).
return cedulas.All(ValidadorCedula.EsValida) ? 0 : 1;
