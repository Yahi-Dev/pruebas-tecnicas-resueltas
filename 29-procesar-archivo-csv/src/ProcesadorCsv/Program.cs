// PARA USAR ESTE ARCHIVO
// Qué hace: lee las rutas de los argumentos (o usa las de por defecto), procesa el CSV, escribe los reportes,
//           imprime un resumen y termina con un código de salida que un script o un job puede revisar.
// Dónde va: src/ProcesadorCsv/Program.cs (top-level statements).
// Depende de: ProcesadorTransacciones.cs.
// Uso (desde la carpeta 29-procesar-archivo-csv): dotnet run --project src/ProcesadorCsv -- [archivo.csv] [carpetaSalida]
// Códigos de salida: 0 todo bien | 1 no existe el archivo | 2 terminó pero hubo líneas malas | 3 error al leer o escribir.

using System.Globalization;
using ProcesadorCsv;

// OJO: sin UTF-8 la consola de Windows muestra mal las tildes ("LÃ­nea").
Console.OutputEncoding = System.Text.Encoding.UTF8;

// PASO 1: rutas. CAMBIA AQUÍ los valores por defecto. Las relativas salen de la carpeta desde donde corres el comando.
var rutaEntrada = Path.GetFullPath(args.Length > 0 ? args[0] : Path.Combine("datos", "transacciones.csv"));
var carpetaSalida = Path.GetFullPath(args.Length > 1 ? args[1] : "salida");

if (!File.Exists(rutaEntrada))
{
    Console.Error.WriteLine($"No se encontró el archivo: {rutaEntrada}");
    Console.Error.WriteLine("Uso: dotnet run --project src/ProcesadorCsv -- [archivo.csv] [carpetaSalida]");
    return 1;
}

try
{
    // PASO 2: procesar y escribir los dos reportes.
    var resultado = ProcesadorTransacciones.ProcesarArchivo(rutaEntrada);
    ProcesadorTransacciones.EscribirReportes(resultado, carpetaSalida);

    // PASO 3: resumen en consola.
    var cultura = CultureInfo.InvariantCulture;
    Console.WriteLine($"Archivo: {rutaEntrada}");
    Console.WriteLine($"Líneas de datos: {resultado.LineasLeidas} | válidas: {resultado.TransaccionesValidas} | con error: {resultado.Errores.Count}");
    Console.WriteLine();
    Console.WriteLine($"{"Cuenta",-12} {"Cant.",5} {"Depósitos",14} {"Retiros",14} {"Neto",14}");
    foreach (var t in resultado.Totales)
        Console.WriteLine($"{t.Cuenta,-12} {t.Cantidad,5} {t.Depositos.ToString("N2", cultura),14} {t.Retiros.ToString("N2", cultura),14} {t.Neto.ToString("N2", cultura),14}");

    if (resultado.Errores.Count > 0)
    {
        Console.WriteLine();
        Console.WriteLine("Líneas con error:");
        foreach (var e in resultado.Errores)
            Console.WriteLine($"  Línea {e.NumeroLinea}: {e.Motivo}");
    }

    Console.WriteLine();
    Console.WriteLine($"Reportes en {carpetaSalida}: {ProcesadorTransacciones.ArchivoTotales} y {ProcesadorTransacciones.ArchivoErrores}");
    return resultado.Errores.Count == 0 ? 0 : 2;
}
catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
{
    // OJO: el caso típico es tener reporte-totales.csv abierto en Excel: Excel bloquea el archivo y no se puede escribir.
    Console.Error.WriteLine($"No se pudo leer o escribir un archivo: {ex.Message}");
    return 3;
}
