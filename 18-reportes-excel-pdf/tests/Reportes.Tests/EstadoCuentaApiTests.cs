// PARA USAR ESTE ARCHIVO
// Qué hace: tests de integración de los endpoints con WebApplicationFactory: content-type, nombre del archivo
//           (Content-Disposition), contenido del Excel, firma del PDF, 400 por rango inválido, 404 y la página.
// Dónde va: tests/Reportes.Tests/
// Depende de: Program.cs (public partial class Program) y los datos de Cuentas/DatosEjemplo.cs.

using System.Net;
using System.Net.Http.Json;
using System.Text;
using ClosedXML.Excel;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Reportes.Api.EstadosCuenta;
using Reportes.Api.Exportacion;

namespace Reportes.Tests;

public class EstadoCuentaApiTests : IClassFixture<WebApplicationFactory<Program>>
{
    // Cuenta 1 (1001-0001) de DatosEjemplo en enero de 2026: 9 movimientos. Calculado a mano:
    // saldo inicial 35,000.00; débitos 40,018.60; créditos 65,039.35; saldo final 60,020.75.
    private const string Enero = "desde=2026-01-01&hasta=2026-01-31";

    private readonly HttpClient _cliente;

    public EstadoCuentaApiTests(WebApplicationFactory<Program> factory)
    {
        _cliente = factory.CreateClient();
    }

    [Fact]
    public async Task DescargarExcel_Enero_DevuelveXlsxConNombreDeArchivoYTotales()
    {
        // Act
        var respuesta = await _cliente.GetAsync($"/api/cuentas/1/estado-cuenta/excel?{Enero}");

        // Assert
        respuesta.StatusCode.Should().Be(HttpStatusCode.OK);
        respuesta.Content.Headers.ContentType!.MediaType.Should().Be(ExcelEstadoCuenta.ContentType);
        respuesta.Content.Headers.ContentDisposition!.DispositionType.Should().Be("attachment");
        respuesta.Content.Headers.ContentDisposition.FileName.Should().Be("estado-cuenta-1001-0001-20260101-20260131.xlsx");

        using var libro = new XLWorkbook(new MemoryStream(await respuesta.Content.ReadAsByteArrayAsync()));
        var hoja = libro.Worksheet(1);
        var filaTotales = ExcelEstadoCuenta.FilaEncabezado + 9 + 1;
        hoja.Cell(filaTotales, 1).GetString().Should().Be("Totales");
        hoja.Cell(filaTotales, 4).GetValue<decimal>().Should().Be(40_018.60m);
        hoja.Cell(filaTotales, 5).GetValue<decimal>().Should().Be(65_039.35m);
        hoja.Cell(filaTotales, 6).GetValue<decimal>().Should().Be(60_020.75m);
    }

    [Fact]
    public async Task DescargarPdf_Enero_DevuelvePdfConNombreDeArchivo()
    {
        // Act
        var respuesta = await _cliente.GetAsync($"/api/cuentas/1/estado-cuenta/pdf?{Enero}");

        // Assert
        respuesta.StatusCode.Should().Be(HttpStatusCode.OK);
        respuesta.Content.Headers.ContentType!.MediaType.Should().Be("application/pdf");
        respuesta.Content.Headers.ContentDisposition!.FileName.Should().Be("estado-cuenta-1001-0001-20260101-20260131.pdf");
        var archivo = await respuesta.Content.ReadAsByteArrayAsync();
        Encoding.ASCII.GetString(archivo, 0, 4).Should().Be("%PDF");
    }

    [Fact]
    public async Task Consultar_Enero_DevuelveLosMismosNumerosEnJson()
    {
        // Act
        var estado = await _cliente.GetFromJsonAsync<EstadoCuenta>($"/api/cuentas/1/estado-cuenta?{Enero}");

        // Assert
        estado!.SaldoInicial.Should().Be(35_000m);
        estado.Movimientos.Should().HaveCount(9);
        estado.TotalDebitos.Should().Be(40_018.60m);
        estado.TotalCreditos.Should().Be(65_039.35m);
        estado.SaldoFinal.Should().Be(60_020.75m);
    }

    [Theory]
    [InlineData("desde=2026-03-01&hasta=2026-01-31", "Desde")] // desde posterior a hasta
    [InlineData("desde=2026-01-01&hasta=2027-01-01", "Hasta")] // más de un año
    [InlineData("hasta=2026-01-31", "Desde")]                  // falta desde
    [InlineData("desde=2026-13-01&hasta=2026-01-31", "Desde")] // fecha que no existe
    public async Task DescargarExcel_RangoInvalido_Devuelve400ConElCampo(string filtro, string campo)
    {
        // Act
        var respuesta = await _cliente.GetAsync($"/api/cuentas/1/estado-cuenta/excel?{filtro}");

        // Assert
        respuesta.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var problema = await respuesta.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        problema!.Errors.Should().ContainKey(campo);
    }

    [Fact]
    public async Task DescargarPdf_UnAnioExacto_Devuelve200()
    {
        // Act
        var respuesta = await _cliente.GetAsync("/api/cuentas/1/estado-cuenta/pdf?desde=2026-01-01&hasta=2026-12-31");

        // Assert
        respuesta.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task DescargarPdf_CuentaInexistente_Devuelve404ConProblemDetails()
    {
        // Act
        var respuesta = await _cliente.GetAsync($"/api/cuentas/99/estado-cuenta/pdf?{Enero}");

        // Assert
        respuesta.StatusCode.Should().Be(HttpStatusCode.NotFound);
        respuesta.Content.Headers.ContentType!.MediaType.Should().Be("application/problem+json");
    }

    [Fact]
    public async Task PaginaDeInicio_Raiz_DevuelveElFormularioDeDescarga()
    {
        // Act
        var html = await _cliente.GetStringAsync("/");

        // Assert
        html.Should().Contain("Descargar Excel").And.Contain("Descargar PDF");
    }
}
