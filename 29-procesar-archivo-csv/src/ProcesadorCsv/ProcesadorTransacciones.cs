// PARA USAR ESTE ARCHIVO
// Qué hace: recorre el archivo línea por línea (sin cargarlo entero), acumula totales por cuenta, registra cada
//           línea mala con su número y motivo, y escribe reporte-totales.csv y errores.csv en UTF-8 con BOM.
// Dónde va: junto a LectorCsv.cs y ParserTransaccion.cs.
// Depende de: ParserTransaccion (validar cada línea) y LectorCsv (escapar al escribir).
// VA CONECTADO CON: Program.cs (rutas, resumen en consola y código de salida).

using System.Globalization;
using System.Text;

namespace ProcesadorCsv;

// Una fila de reporte-totales.csv.
public sealed class TotalCuenta(string cuenta)
{
    public string Cuenta { get; } = cuenta;
    public int Cantidad { get; set; }
    public decimal Depositos { get; set; }
    public decimal Retiros { get; set; }
    public decimal Neto => Depositos - Retiros;
}

// Una fila de errores.csv. NumeroLinea cuenta el encabezado como línea 1 (igual que un editor de texto).
public sealed record LineaConError(int NumeroLinea, string Motivo, string Contenido);

public sealed record ResultadoProceso(IReadOnlyList<TotalCuenta> Totales, IReadOnlyList<LineaConError> Errores, int LineasLeidas, int TransaccionesValidas);

public static class ProcesadorTransacciones
{
    public const string ArchivoTotales = "reporte-totales.csv";
    public const string ArchivoErrores = "errores.csv";

    // OJO: File.ReadLines lee de a una línea mientras el foreach avanza; File.ReadAllLines cargaría todo en memoria.
    public static ResultadoProceso ProcesarArchivo(string ruta) => Procesar(File.ReadLines(ruta));

    public static ResultadoProceso Procesar(IEnumerable<string> lineas)
    {
        var totales = new Dictionary<string, TotalCuenta>();
        // OJO: si el archivo puede traer millones de líneas malas, escribe cada error directo al archivo en vez de juntarlos aquí.
        var errores = new List<LineaConError>();
        var numeroLinea = 0;
        var validas = 0;

        foreach (var linea in lineas)
        {
            numeroLinea++;

            // PASO 1: la primera línea es el encabezado; si no es el esperado se avisa, pero se sigue.
            if (numeroLinea == 1)
            {
                if (!linea.Trim().Equals(ParserTransaccion.Encabezado, StringComparison.OrdinalIgnoreCase))
                    errores.Add(new LineaConError(1, $"Encabezado inesperado; se esperaba '{ParserTransaccion.Encabezado}'.", linea));
                continue;
            }

            // PASO 2: cada línea mala se anota con su número y motivo, y el proceso sigue con la siguiente.
            if (!ParserTransaccion.TryParsear(linea, out var transaccion, out var motivo))
            {
                errores.Add(new LineaConError(numeroLinea, motivo, linea));
                continue;
            }

            // PASO 3: acumular en el total de la cuenta (un Dictionary: memoria por cuenta, no por línea).
            if (!totales.TryGetValue(transaccion.Cuenta, out var total))
                totales[transaccion.Cuenta] = total = new TotalCuenta(transaccion.Cuenta);

            total.Cantidad++;
            if (transaccion.Tipo == TipoTransaccion.Deposito)
                total.Depositos += transaccion.Monto;
            else
                total.Retiros += transaccion.Monto;
            validas++;
        }

        if (numeroLinea == 0)
            errores.Add(new LineaConError(1, "El archivo está vacío: falta el encabezado.", string.Empty));

        var ordenados = totales.Values.OrderBy(t => t.Cuenta, StringComparer.Ordinal).ToList();
        return new ResultadoProceso(ordenados, errores, Math.Max(numeroLinea - 1, 0), validas);
    }

    public static void EscribirReportes(ResultadoProceso resultado, string carpetaSalida)
    {
        Directory.CreateDirectory(carpetaSalida);

        // SIN ESTO NO FUNCIONA: sin el BOM, Excel abre el CSV como ANSI y muestra "DepÃ³sitos" en vez de "Depósitos".
        var utf8ConBom = new UTF8Encoding(encoderShouldEmitUTF8Identifier: true);

        using (var totales = new StreamWriter(Path.Combine(carpetaSalida, ArchivoTotales), append: false, utf8ConBom))
        {
            totales.WriteLine("Cuenta,Cantidad,Depósitos,Retiros,Neto");
            foreach (var t in resultado.Totales)
                totales.WriteLine(string.Join(LectorCsv.Separador,
                    LectorCsv.Escapar(t.Cuenta), t.Cantidad, Monto(t.Depositos), Monto(t.Retiros), Monto(t.Neto)));
        }

        using var errores = new StreamWriter(Path.Combine(carpetaSalida, ArchivoErrores), append: false, utf8ConBom);
        errores.WriteLine("Línea,Motivo,Contenido");
        foreach (var e in resultado.Errores)
            errores.WriteLine(string.Join(LectorCsv.Separador, e.NumeroLinea, LectorCsv.Escapar(e.Motivo), LectorCsv.Escapar(e.Contenido)));
    }

    // Punto decimal siempre (el mismo formato que la entrada), sin separador de miles.
    private static string Monto(decimal valor) => valor.ToString("0.00", CultureInfo.InvariantCulture);
}
