// PARA USAR ESTE ARCHIVO
// Qué hace: tests del parser de líneas CSV: comas dentro de comillas, comillas escapadas (""), campos vacíos,
//           comillas sin cerrar, y del escape al escribir.
// Dónde va: tests/ProcesadorCsv.Tests/
// Depende de: LectorCsv.
// OJO: los campos esperados van unidos con '|' porque [InlineData] no acepta arreglos de forma cómoda.

namespace ProcesadorCsv.Tests;

public class LectorCsvTests
{
    [Theory]
    [InlineData("a,b,c", "a|b|c")]
    [InlineData("2026-11-05,1000000001,Retiro,1200.00,\"Pago, servicios\"", "2026-11-05|1000000001|Retiro|1200.00|Pago, servicios")]
    [InlineData("x,\"Cheque \"\"devuelto\"\"\",y", "x|Cheque \"devuelto\"|y")]   // "" dentro de comillas = una comilla
    [InlineData("a,,c", "a||c")]                                             // campo vacío en el medio
    [InlineData("a,b,", "a|b|")]                                             // campo vacío al final
    [InlineData("\"\",b", "|b")]                                             // campo vacío entre comillas
    [InlineData("solo", "solo")]
    [InlineData("", "")]                                                     // una línea vacía es un campo vacío
    public void TryDividir_LineaBienFormada_DevuelveLosCampos(string linea, string camposEsperados)
    {
        // Arrange: casos en InlineData

        // Act
        var ok = LectorCsv.TryDividir(linea, out var campos);

        // Assert
        Assert.True(ok);
        Assert.Equal(camposEsperados.Split('|'), campos);
    }

    [Theory]
    [InlineData("a,\"sin cerrar")]
    [InlineData("\"")]
    [InlineData("a,\"uno\"\",b")]   // la comilla doble escapa, así que la del campo nunca cierra
    public void TryDividir_ComillasSinCerrar_DevuelveFalse(string linea)
    {
        // Arrange: casos en InlineData

        // Act
        var ok = LectorCsv.TryDividir(linea, out _);

        // Assert
        Assert.False(ok);
    }

    [Theory]
    [InlineData("simple", "simple")]
    [InlineData("Pago, servicios", "\"Pago, servicios\"")]
    [InlineData("Cheque \"devuelto\"", "\"Cheque \"\"devuelto\"\"\"")]
    [InlineData("", "")]
    public void Escapar_ValorConComaOComillas_LoEnvuelveEnComillas(string valor, string esperado)
    {
        // Arrange: casos en InlineData

        // Act
        var escapado = LectorCsv.Escapar(valor);

        // Assert
        Assert.Equal(esperado, escapado);
    }

    [Theory]
    [InlineData("Pago, servicios")]
    [InlineData("Cheque \"devuelto\", con coma")]
    public void EscaparYDividir_IdaYVuelta_DevuelveElMismoTexto(string valor)
    {
        // Arrange
        var linea = $"{LectorCsv.Escapar(valor)},otro";

        // Act
        LectorCsv.TryDividir(linea, out var campos);

        // Assert
        Assert.Equal([valor, "otro"], campos);
    }
}
