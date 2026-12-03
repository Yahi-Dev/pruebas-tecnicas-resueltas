// PARA USAR ESTE ARCHIVO
// Qué hace: convierte un EstadoCuenta en un .xlsx con ClosedXML: datos de la cuenta arriba, encabezado de la tabla en
//           negrita, montos con formato #,##0.00, fila de totales, encabezado inmovilizado y columnas ajustadas.
// Dónde va: Exportacion/
// Depende de: el paquete ClosedXML 0.105.1 y el record EstadoCuenta.
// Se usa así: return File(ExcelEstadoCuenta.Generar(estado), ExcelEstadoCuenta.ContentType, "archivo.xlsx");

using System.Globalization;
using ClosedXML.Excel;
using Reportes.Api.EstadosCuenta;

namespace Reportes.Api.Exportacion;

public static class ExcelEstadoCuenta
{
    public const string ContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    // CAMBIA AQUÍ: formatos. Excel muestra comas y puntos según la configuración regional de quien abre el archivo.
    public const string FormatoMonto = "#,##0.00";
    public const string FormatoFecha = "dd/MM/yyyy";

    // Fila del encabezado de la tabla; arriba quedan los datos de la cuenta. Los tests leen el archivo a partir de aquí.
    public const int FilaEncabezado = 7;

    private static readonly string[] Titulos = ["Fecha", "Descripción", "Referencia", "Débito", "Crédito", "Saldo"];

    public static byte[] Generar(EstadoCuenta estado)
    {
        using var libro = new XLWorkbook();
        // OJO: el nombre de la hoja admite máximo 31 caracteres y no puede llevar : \ / ? * [ ]
        var hoja = libro.Worksheets.Add("Estado de cuenta");

        // PASO 1: datos de la cuenta (filas 1 a 5).
        hoja.Cell(1, 1).Value = "Estado de cuenta";
        hoja.Cell(1, 1).Style.Font.Bold = true;
        hoja.Cell(1, 1).Style.Font.FontSize = 14;
        Dato(hoja, 2, "Cuenta", $"{estado.NumeroCuenta} ({estado.TipoCuenta}, {estado.Moneda})");
        Dato(hoja, 3, "Titular", estado.Titular);
        Dato(hoja, 4, "Período", $"{Fecha(estado.Desde)} al {Fecha(estado.Hasta)}");
        Dato(hoja, 5, "Saldo inicial", estado.SaldoInicial);
        hoja.Cell(5, 2).Style.NumberFormat.Format = FormatoMonto;

        // PASO 2: encabezado de la tabla en negrita y con fondo.
        for (var columna = 1; columna <= Titulos.Length; columna++)
            hoja.Cell(FilaEncabezado, columna).Value = Titulos[columna - 1];

        var encabezado = hoja.Range(FilaEncabezado, 1, FilaEncabezado, Titulos.Length);
        encabezado.Style.Font.Bold = true;
        encabezado.Style.Fill.BackgroundColor = XLColor.LightGray;

        // PASO 3: una fila por movimiento.
        // OJO: montos y fechas van como número y fecha, no como texto ya formateado; si no, Excel no puede sumarlos ni ordenarlos.
        var fila = FilaEncabezado + 1;
        foreach (var linea in estado.Movimientos)
        {
            hoja.Cell(fila, 1).Value = linea.FechaUtc;
            hoja.Cell(fila, 2).Value = linea.Descripcion;
            hoja.Cell(fila, 3).Value = linea.Referencia;
            if (linea.Debito != 0)
                hoja.Cell(fila, 4).Value = linea.Debito;
            if (linea.Credito != 0)
                hoja.Cell(fila, 5).Value = linea.Credito;
            hoja.Cell(fila, 6).Value = linea.Saldo;
            fila++;
        }

        // PASO 4: fila de totales, justo debajo del último movimiento.
        // CAMBIA AQUÍ: si prefieres que Excel recalcule al editar, usa fórmulas:
        //   hoja.Cell(fila, 4).FormulaA1 = $"SUM(D{FilaEncabezado + 1}:D{fila - 1})";
        hoja.Cell(fila, 1).Value = "Totales";
        hoja.Cell(fila, 4).Value = estado.TotalDebitos;
        hoja.Cell(fila, 5).Value = estado.TotalCreditos;
        hoja.Cell(fila, 6).Value = estado.SaldoFinal;
        var totales = hoja.Range(fila, 1, fila, Titulos.Length);
        totales.Style.Font.Bold = true;
        totales.Style.Border.TopBorder = XLBorderStyleValues.Thin;

        // PASO 5: formato de fechas y montos (de la primera fila de datos hasta la de totales).
        hoja.Range(FilaEncabezado + 1, 1, fila, 1).Style.DateFormat.Format = FormatoFecha;
        hoja.Range(FilaEncabezado + 1, 4, fila, 6).Style.NumberFormat.Format = FormatoMonto;

        // PASO 6: inmovilizar hasta el encabezado (al bajar, los títulos no se mueven) y ajustar el ancho de las columnas.
        hoja.SheetView.FreezeRows(FilaEncabezado);
        hoja.Columns(1, Titulos.Length).AdjustToContents();

        using var memoria = new MemoryStream();
        libro.SaveAs(memoria);
        return memoria.ToArray();
    }

    private static void Dato(IXLWorksheet hoja, int fila, string etiqueta, XLCellValue valor)
    {
        hoja.Cell(fila, 1).Value = etiqueta;
        hoja.Cell(fila, 1).Style.Font.Bold = true;
        hoja.Cell(fila, 2).Value = valor;
    }

    // OJO: con InvariantCulture; si no, la "/" del formato se cambia por el separador de fechas de la cultura del servidor.
    private static string Fecha(DateOnly fecha) => fecha.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
}
