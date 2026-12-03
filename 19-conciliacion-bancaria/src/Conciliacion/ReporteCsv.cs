// PARA USAR ESTE ARCHIVO
// Qué hace: escribe el resultado en un CSV que abre Excel (una fila por partida) y, si hubo líneas malas, otro CSV con
//           los errores de lectura.
// Dónde va: raíz del proyecto.
// Depende de: Movimiento.cs.
// OJO: UTF-8 CON BOM (new UTF8Encoding(true)). Sin el BOM, Excel abre el archivo como ANSI y las tildes salen como
//      "DepÃ³sito".

using System.Globalization;
using System.Text;

namespace Conciliacion;

public static class ReporteCsv
{
    public static void EscribirPartidas(ResultadoConciliacion resultado, string ruta)
    {
        using var escritor = Crear(ruta);
        escritor.WriteLine("Estado,Referencia,FechaBanco,MontoBanco,FechaRegistro,MontoRegistro,Diferencia,Detalle");

        foreach (var p in resultado.Partidas)
        {
            escritor.WriteLine(string.Join(",",
                p.Estado,
                Campo(p.Referencia),
                Fecha(p.Banco),
                Numero(p.Banco?.Monto),
                Fecha(p.Registro),
                Numero(p.Registro?.Monto),
                Numero(p.Diferencia),
                Campo(p.Detalle)));
        }
    }

    public static void EscribirErrores(IEnumerable<(string Archivo, ErrorLectura Error)> errores, string ruta)
    {
        using var escritor = Crear(ruta);
        escritor.WriteLine("Archivo,Linea,Motivo,Contenido");
        foreach (var (archivo, error) in errores)
            escritor.WriteLine(string.Join(",", Campo(archivo), error.Linea, Campo(error.Motivo), Campo(error.Contenido)));
    }

    private static StreamWriter Crear(string ruta)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(ruta))!);
        return new StreamWriter(ruta, append: false, new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
    }

    // Entre comillas si trae coma, comilla o salto de línea; la comilla de adentro se duplica.
    private static string Campo(string texto) =>
        texto.IndexOfAny([',', '"', '\n', '\r']) >= 0 ? $"\"{texto.Replace("\"", "\"\"")}\"" : texto;

    // Números y fechas en formato fijo (punto decimal, yyyy-MM-dd) para que otro programa los pueda leer.
    private static string Numero(decimal? monto) => monto?.ToString("0.00", CultureInfo.InvariantCulture) ?? "";

    private static string Fecha(Movimiento? movimiento) =>
        movimiento?.Fecha.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? "";
}
