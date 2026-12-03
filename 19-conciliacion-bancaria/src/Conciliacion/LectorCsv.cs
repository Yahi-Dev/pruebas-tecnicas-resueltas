// PARA USAR ESTE ARCHIVO
// Qué hace: lee un CSV "Fecha,Referencia,Descripcion,Monto" con encabezado. Las líneas malas no detienen la lectura:
//           se guardan con su número y el motivo, y el proceso sigue.
// Dónde va: raíz del proyecto.
// Depende de: Movimiento.cs.
// CAMBIA AQUÍ: el orden de las columnas y los formatos (fecha yyyy-MM-dd, punto decimal) si tu archivo es distinto.

using System.Globalization;
using System.Text;

namespace Conciliacion;

public static class LectorCsv
{
    private const int Columnas = 4;

    // File.ReadLines lee línea por línea (no carga el archivo entero en memoria, a diferencia de ReadAllLines).
    public static LecturaCsv Leer(string ruta) => Leer(File.ReadLines(ruta));

    public static LecturaCsv Leer(IEnumerable<string> lineas)
    {
        var movimientos = new List<Movimiento>();
        var errores = new List<ErrorLectura>();
        var numero = 0;

        foreach (var linea in lineas)
        {
            numero++;
            if (numero == 1 || string.IsNullOrWhiteSpace(linea))
                continue;   // encabezado y líneas vacías

            var campos = DividirCampos(linea);
            if (campos.Count != Columnas)
            {
                errores.Add(new ErrorLectura(numero, $"Se esperaban {Columnas} columnas y hay {campos.Count}.", linea));
                continue;
            }

            // OJO: siempre con CultureInfo.InvariantCulture. Con la cultura de la máquina, "1500.50" puede leerse como
            //      150050 (si la coma es el separador decimal) o la fecha en otro orden.
            if (!DateOnly.TryParseExact(campos[0].Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var fecha))
            {
                errores.Add(new ErrorLectura(numero, $"Fecha inválida: '{campos[0]}'.", linea));
                continue;
            }

            if (!decimal.TryParse(campos[3].Trim(), NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint,
                    CultureInfo.InvariantCulture, out var monto))
            {
                errores.Add(new ErrorLectura(numero, $"Monto inválido: '{campos[3]}'.", linea));
                continue;
            }

            movimientos.Add(new Movimiento(numero, fecha, campos[1].Trim(), campos[2].Trim(), monto));
        }

        return new LecturaCsv(movimientos, errores);
    }

    // Separa por comas respetando las comillas: "Pago a proveedor, factura 88" es un solo campo y "" dentro de comillas
    // es una comilla. Un Split(',') rompería esa línea en dos.
    public static List<string> DividirCampos(string linea)
    {
        var campos = new List<string>();
        var actual = new StringBuilder();
        var entreComillas = false;

        for (var i = 0; i < linea.Length; i++)
        {
            var c = linea[i];
            if (entreComillas)
            {
                if (c == '"' && i + 1 < linea.Length && linea[i + 1] == '"')
                {
                    actual.Append('"');
                    i++;
                }
                else if (c == '"')
                    entreComillas = false;
                else
                    actual.Append(c);
            }
            else if (c == '"')
                entreComillas = true;
            else if (c == ',')
            {
                campos.Add(actual.ToString());
                actual.Clear();
            }
            else
                actual.Append(c);
        }

        campos.Add(actual.ToString());
        return campos;
    }
}
