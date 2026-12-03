// PARA USAR ESTE ARCHIVO
// Qué hace: convierte un EstadoCuenta en PDF con QuestPDF: encabezado con los datos de la cuenta (se repite en cada página),
//           tabla de movimientos con los títulos repetidos, fila de totales y "Página X de Y" al pie.
// Dónde va: Exportacion/
// Depende de: el paquete QuestPDF 2026.9.2 y el record EstadoCuenta.
// SIN ESTO NO FUNCIONA: QuestPDF.Settings.License = LicenseType.Community; antes del primer PDF (está en Program.cs).
// Se usa así: return File(PdfEstadoCuenta.Generar(estado), PdfEstadoCuenta.ContentType, "archivo.pdf");

using System.Globalization;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using Reportes.Api.EstadosCuenta;

namespace Reportes.Api.Exportacion;

public static class PdfEstadoCuenta
{
    public const string ContentType = "application/pdf";

    // CAMBIA AQUÍ: nombre del banco y cultura de números y fechas (InvariantCulture escribe 1,234.56).
    private const string NombreBanco = "Banco Ejemplo";
    private static readonly CultureInfo Cultura = CultureInfo.InvariantCulture;

    public static byte[] Generar(EstadoCuenta estado)
    {
        var documento = Document.Create(contenedor =>
        {
            contenedor.Page(pagina =>
            {
                pagina.Size(PageSizes.Letter);
                pagina.Margin(1.5f, Unit.Centimetre);
                pagina.DefaultTextStyle(estilo => estilo.FontSize(9));

                // Header y Footer se repiten en cada página; Content se reparte en las páginas que haga falta.
                pagina.Header().Element(c => Encabezado(c, estado));
                pagina.Content().PaddingVertical(10).Element(c => Tabla(c, estado));
                pagina.Footer().Element(c => PieDePagina(c, estado));
            });
        });

        return documento.GeneratePdf();
    }

    // PASO 1: encabezado con el banco y los datos de la cuenta.
    private static void Encabezado(IContainer contenedor, EstadoCuenta estado)
    {
        contenedor.Column(columna =>
        {
            columna.Item().Row(fila =>
            {
                fila.RelativeItem().Text(NombreBanco).FontSize(16).Bold().FontColor(Colors.Blue.Darken3);
                fila.RelativeItem().AlignRight().Text("Estado de cuenta").FontSize(14).SemiBold();
            });

            columna.Item().PaddingTop(6).Row(fila =>
            {
                fila.RelativeItem().Column(datos =>
                {
                    datos.Item().Text($"Titular: {estado.Titular}");
                    datos.Item().Text($"Cuenta: {estado.NumeroCuenta} ({estado.TipoCuenta}, {estado.Moneda})");
                });
                fila.RelativeItem().Column(datos =>
                {
                    datos.Item().AlignRight().Text($"Período: {Fecha(estado.Desde)} al {Fecha(estado.Hasta)}");
                    datos.Item().AlignRight().Text($"Saldo inicial: {Monto(estado.SaldoInicial)}");
                });
            });

            columna.Item().PaddingTop(6).LineHorizontal(1).LineColor(Colors.Grey.Medium);
        });
    }

    // PASO 2: tabla de movimientos. table.Header repite los títulos arriba de cada página.
    private static void Tabla(IContainer contenedor, EstadoCuenta estado)
    {
        contenedor.Table(tabla =>
        {
            // CAMBIA AQUÍ: columnas. ConstantColumn = ancho fijo en puntos; RelativeColumn = proporción del resto.
            tabla.ColumnsDefinition(columnas =>
            {
                columnas.ConstantColumn(60);
                columnas.RelativeColumn(3);
                columnas.RelativeColumn(1.6f);
                columnas.RelativeColumn(1.4f);
                columnas.RelativeColumn(1.4f);
                columnas.RelativeColumn(1.5f);
            });

            tabla.Header(encabezado =>
            {
                encabezado.Cell().Element(CeldaTitulo).Text("Fecha");
                encabezado.Cell().Element(CeldaTitulo).Text("Descripción");
                encabezado.Cell().Element(CeldaTitulo).Text("Referencia");
                encabezado.Cell().Element(CeldaTitulo).AlignRight().Text("Débito");
                encabezado.Cell().Element(CeldaTitulo).AlignRight().Text("Crédito");
                encabezado.Cell().Element(CeldaTitulo).AlignRight().Text("Saldo");
            });

            // OJO: las celdas se llenan en orden, de izquierda a derecha; 6 Cell() por movimiento = una fila.
            foreach (var linea in estado.Movimientos)
            {
                tabla.Cell().Element(Celda).Text(linea.FechaUtc.ToString("dd/MM/yyyy", Cultura));
                tabla.Cell().Element(Celda).Text(linea.Descripcion);
                tabla.Cell().Element(Celda).Text(linea.Referencia);
                tabla.Cell().Element(Celda).AlignRight().Text(linea.Debito == 0 ? "" : Monto(linea.Debito));
                tabla.Cell().Element(Celda).AlignRight().Text(linea.Credito == 0 ? "" : Monto(linea.Credito));
                tabla.Cell().Element(Celda).AlignRight().Text(Monto(linea.Saldo));
            }

            if (estado.Movimientos.Count == 0)
                tabla.Cell().ColumnSpan(6).Element(Celda).Text("No hay movimientos en el período.").Italic();

            // PASO 3: fila de totales.
            tabla.Cell().ColumnSpan(3).Element(CeldaTotal).Text("Totales");
            tabla.Cell().Element(CeldaTotal).AlignRight().Text(Monto(estado.TotalDebitos));
            tabla.Cell().Element(CeldaTotal).AlignRight().Text(Monto(estado.TotalCreditos));
            tabla.Cell().Element(CeldaTotal).AlignRight().Text(Monto(estado.SaldoFinal));
        });
    }

    // PASO 4: pie con la fecha de emisión y el número de página (QuestPDF sabe el total al terminar de armar el documento).
    private static void PieDePagina(IContainer contenedor, EstadoCuenta estado)
    {
        contenedor.Row(fila =>
        {
            fila.RelativeItem()
                .Text($"Generado el {estado.GeneradoUtc.ToString("dd/MM/yyyy HH:mm", Cultura)} UTC")
                .FontSize(8).FontColor(Colors.Grey.Darken1);

            fila.RelativeItem().AlignRight().Text(texto =>
            {
                texto.DefaultTextStyle(estilo => estilo.FontSize(8));
                texto.Span("Página ");
                texto.CurrentPageNumber();
                texto.Span(" de ");
                texto.TotalPages();
            });
        });
    }

    private static IContainer CeldaTitulo(IContainer celda) =>
        celda.Background(Colors.Grey.Lighten3).PaddingVertical(4).PaddingHorizontal(3).DefaultTextStyle(e => e.SemiBold());

    private static IContainer Celda(IContainer celda) =>
        celda.BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).PaddingVertical(3).PaddingHorizontal(3);

    private static IContainer CeldaTotal(IContainer celda) =>
        celda.BorderTop(1).PaddingVertical(4).PaddingHorizontal(3).DefaultTextStyle(e => e.Bold());

    private static string Monto(decimal valor) => valor.ToString("#,##0.00", Cultura);

    private static string Fecha(DateOnly fecha) => fecha.ToString("dd/MM/yyyy", Cultura);
}
