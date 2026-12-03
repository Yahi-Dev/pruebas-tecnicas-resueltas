// PARA USAR ESTE ARCHIVO
// Qué hace: tests de los generadores: el Excel se lee de vuelta con ClosedXML (filas, totales, negrita, formato e
//           inmovilizado) y el PDF se revisa por su firma %PDF.
// Dónde va: tests/Reportes.Tests/
// Depende de: DatosDePrueba.cs.

using System.Text;
using ClosedXML.Excel;
using FluentAssertions;
using QuestPDF.Infrastructure;
using Reportes.Api.EstadosCuenta;
using Reportes.Api.Exportacion;

namespace Reportes.Tests;

public class ReportesTests
{
    private const int Encabezado = ExcelEstadoCuenta.FilaEncabezado;

    public ReportesTests()
    {
        // SIN ESTO NO FUNCIONA: en la API lo pone Program.cs; aquí el generador de PDF se llama sin levantar la API.
        QuestPDF.Settings.License = LicenseType.Community;
    }

    [Fact]
    public void ExcelGenerar_Enero_TieneUnaFilaPorMovimientoYLaFilaDeTotales()
    {
        // Arrange
        var estado = DatosDePrueba.EstadoDeEnero();

        // Act
        var archivo = ExcelEstadoCuenta.Generar(estado);

        // Assert: se abre de vuelta con ClosedXML, como lo abriría Excel.
        using var libro = new XLWorkbook(new MemoryStream(archivo));
        var hoja = libro.Worksheet(1);
        var filaTotales = Encabezado + estado.Movimientos.Count + 1;

        hoja.Cell(Encabezado, 1).GetString().Should().Be("Fecha");
        hoja.Cell(Encabezado + 1, 3).GetString().Should().Be("REF002");
        hoja.Cell(Encabezado + 3, 6).GetValue<decimal>().Should().Be(2_250.25m);
        hoja.Cell(filaTotales, 1).GetString().Should().Be("Totales");
        hoja.Cell(filaTotales, 4).GetValue<decimal>().Should().Be(500.25m);
        hoja.Cell(filaTotales, 5).GetValue<decimal>().Should().Be(1_250.50m);
        hoja.Cell(filaTotales, 6).GetValue<decimal>().Should().Be(2_250.25m);
        hoja.LastRowUsed()!.RowNumber().Should().Be(filaTotales);
    }

    [Fact]
    public void ExcelGenerar_Enero_EncabezadoEnNegritaMontosConFormatoYPanelInmovilizado()
    {
        // Act
        var archivo = ExcelEstadoCuenta.Generar(DatosDePrueba.EstadoDeEnero());

        // Assert
        using var libro = new XLWorkbook(new MemoryStream(archivo));
        var hoja = libro.Worksheet(1);

        hoja.Cell(Encabezado, 4).Style.Font.Bold.Should().BeTrue();
        hoja.Cell(Encabezado + 1, 4).Style.NumberFormat.Format.Should().Be("#,##0.00");
        hoja.Cell(Encabezado + 1, 1).GetDateTime().Should().Be(new DateTime(2026, 1, 1));
        hoja.Cell(5, 2).GetValue<decimal>().Should().Be(1_500m); // saldo inicial
        hoja.SheetView.SplitRow.Should().Be(Encabezado);
        hoja.Column(2).Width.Should().BeGreaterThan(20); // AdjustToContents ensanchó la descripción
    }

    [Fact]
    public void ExcelGenerar_PeriodoSinMovimientos_DejaSoloEncabezadoYTotales()
    {
        // Arrange
        var estado = new EstadoCuentaService(DatosDePrueba.Repositorio())
            .Generar(DatosDePrueba.CuentaId, new DateOnly(2026, 3, 1), new DateOnly(2026, 3, 31))!;

        // Act
        var archivo = ExcelEstadoCuenta.Generar(estado);

        // Assert
        using var libro = new XLWorkbook(new MemoryStream(archivo));
        var hoja = libro.Worksheet(1);
        hoja.Cell(Encabezado + 1, 1).GetString().Should().Be("Totales");
        hoja.Cell(Encabezado + 1, 4).GetValue<decimal>().Should().Be(0m);
        hoja.Cell(Encabezado + 1, 6).GetValue<decimal>().Should().Be(2_151.25m);
    }

    [Fact]
    public void PdfGenerar_Enero_DevuelveUnPdfCompleto()
    {
        // Act
        var archivo = PdfEstadoCuenta.Generar(DatosDePrueba.EstadoDeEnero());

        // Assert: todo PDF empieza con %PDF y termina con %%EOF.
        Encoding.ASCII.GetString(archivo, 0, 4).Should().Be("%PDF");
        Encoding.ASCII.GetString(archivo[^8..]).Should().Contain("%%EOF");
    }

    [Fact]
    public void PdfGenerar_PeriodoSinMovimientos_TambienGeneraElPdf()
    {
        // Arrange
        var estado = new EstadoCuentaService(DatosDePrueba.Repositorio())
            .Generar(DatosDePrueba.CuentaId, new DateOnly(2026, 3, 1), new DateOnly(2026, 3, 31))!;

        // Act
        var archivo = PdfEstadoCuenta.Generar(estado);

        // Assert
        Encoding.ASCII.GetString(archivo, 0, 4).Should().Be("%PDF");
    }
}
