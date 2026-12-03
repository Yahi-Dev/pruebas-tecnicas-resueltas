// PARA USAR ESTE ARCHIVO
// Qué hace: consola de conciliación. Lee el extracto del banco y los registros internos, los cruza, muestra el resumen
//           y escribe salida/reporte-conciliacion.csv (y salida/errores-lectura.csv si hubo líneas malas).
// Uso: dotnet run --project src/Conciliacion -- [extracto.csv] [registros.csv] [carpetaSalida]
//      Sin argumentos usa los archivos de ejemplo de datos/.
// Código de salida (para un proceso programado): 0 todo conciliado, 1 falta un archivo, 2 hay partidas que revisar.

using System.Globalization;
using System.Text;
using Conciliacion;

Console.OutputEncoding = Encoding.UTF8;

// CAMBIA AQUÍ: rutas por defecto.
var rutaBanco = args.Length > 0 ? args[0] : Path.Combine(AppContext.BaseDirectory, "datos", "extracto-banco.csv");
var rutaRegistros = args.Length > 1 ? args[1] : Path.Combine(AppContext.BaseDirectory, "datos", "registros-internos.csv");
var carpetaSalida = args.Length > 2 ? args[2] : "salida";

foreach (var ruta in new[] { rutaBanco, rutaRegistros })
{
    if (!File.Exists(ruta))
    {
        Console.Error.WriteLine($"No existe el archivo: {Path.GetFullPath(ruta)}");
        return 1;
    }
}

// PASO 1: leer los dos archivos. Las líneas malas se informan y no detienen el proceso.
var banco = LectorCsv.Leer(rutaBanco);
var registros = LectorCsv.Leer(rutaRegistros);
var errores = banco.Errores.Select(e => (Archivo: Path.GetFileName(rutaBanco), Error: e))
    .Concat(registros.Errores.Select(e => (Archivo: Path.GetFileName(rutaRegistros), Error: e)))
    .ToList();

Console.WriteLine($"Extracto del banco: {banco.Movimientos.Count} movimientos. Registros internos: {registros.Movimientos.Count}.");
foreach (var (archivo, error) in errores)
    Console.WriteLine($"  Línea {error.Linea} de {archivo} ignorada: {error.Motivo}");

// PASO 2: conciliar.
var resultado = Conciliador.Conciliar(banco.Movimientos, registros.Movimientos);

// PASO 3: resumen en pantalla y reporte.
Console.WriteLine();
Console.WriteLine($"{"Estado",-25} {"Cantidad",8} {"Diferencia",14}");
foreach (var fila in resultado.Resumen())
    Console.WriteLine($"{fila.Estado,-25} {fila.Cantidad,8} {M(fila.Diferencia),14}");
Console.WriteLine();
Console.WriteLine($"Total banco {M(resultado.TotalBanco)} - total registros {M(resultado.TotalRegistros)} = {M(resultado.DiferenciaTotal)}");
Console.WriteLine($"La suma de las diferencias {(resultado.Cuadra ? "cuadra" : "NO cuadra")} con la diferencia de los totales.");

var rutaReporte = Path.Combine(carpetaSalida, "reporte-conciliacion.csv");
ReporteCsv.EscribirPartidas(resultado, rutaReporte);
Console.WriteLine($"Reporte: {Path.GetFullPath(rutaReporte)}");

if (errores.Count > 0)
{
    var rutaErrores = Path.Combine(carpetaSalida, "errores-lectura.csv");
    ReporteCsv.EscribirErrores(errores, rutaErrores);
    Console.WriteLine($"Errores de lectura: {Path.GetFullPath(rutaErrores)}");
}

return resultado.TodoConciliado && errores.Count == 0 ? 0 : 2;

static string M(decimal monto) => monto.ToString("N2", CultureInfo.InvariantCulture);
