// PARA USAR ESTE ARCHIVO
// Qué hace: tests del proceso completo: totales por cuenta, archivo vacío o solo encabezado, líneas malas que no
//           detienen el proceso, el archivo de ejemplo de punta a punta y la escritura de los reportes.
// Dónde va: tests/ProcesadorCsv.Tests/
// Depende de: ProcesadorTransacciones y del archivo datos/transacciones.csv (el .csproj lo copia junto a la DLL).
// OJO: los reportes se escriben en una carpeta temporal propia de cada test y Dispose la borra; nunca en salida/.

using System.Text;

namespace ProcesadorCsv.Tests;

public sealed class ProcesadorTransaccionesTests : IDisposable
{
    private const string Encabezado = "Fecha,Cuenta,Tipo,Monto,Descripcion";

    // xUnit crea una instancia nueva por test: cada test tiene su carpeta.
    private readonly string _carpetaTemporal = Path.Combine(Path.GetTempPath(), $"ProcesadorCsvTests-{Guid.NewGuid():N}");

    public void Dispose()
    {
        if (Directory.Exists(_carpetaTemporal))
            Directory.Delete(_carpetaTemporal, recursive: true);
    }

    [Fact]
    public void Procesar_VariasCuentas_SumaDepositosRetirosYNetoPorCuenta()
    {
        // Arrange
        string[] lineas =
        [
            Encabezado,
            "2026-11-01,B-002,Deposito,100.10,uno",
            "2026-11-01,A-001,Deposito,1000.00,dos",
            "2026-11-02,A-001,Retiro,250.50,tres",
            "2026-11-03,A-001,Deposito,0.50,cuatro",
            "2026-11-03,B-002,Retiro,0.20,\"cinco, con coma\"",
        ];

        // Act
        var resultado = ProcesadorTransacciones.Procesar(lineas);

        // Assert
        Assert.Empty(resultado.Errores);
        Assert.Equal(5, resultado.LineasLeidas);
        Assert.Equal(5, resultado.TransaccionesValidas);
        Assert.Equal(["A-001", "B-002"], resultado.Totales.Select(t => t.Cuenta));   // ordenadas por cuenta

        var a = resultado.Totales[0];
        Assert.Equal(3, a.Cantidad);
        Assert.Equal(1000.50m, a.Depositos);
        Assert.Equal(250.50m, a.Retiros);
        Assert.Equal(750.00m, a.Neto);

        var b = resultado.Totales[1];
        Assert.Equal(2, b.Cantidad);
        Assert.Equal(100.10m, b.Depositos);
        Assert.Equal(0.20m, b.Retiros);
        Assert.Equal(99.90m, b.Neto);
    }

    [Fact]
    public void Procesar_LineasMalasEnMedio_LasAnotaConSuNumeroYSigue()
    {
        // Arrange
        string[] lineas =
        [
            Encabezado,
            "2026-11-01,A-001,Deposito,100.00,ok",
            "2026-11-01,A-001,Deposito,abc,mala",
            "",
            "2026-11-02,A-001,Retiro,40.00,ok",
        ];

        // Act
        var resultado = ProcesadorTransacciones.Procesar(lineas);

        // Assert
        Assert.Equal(2, resultado.TransaccionesValidas);
        Assert.Equal(4, resultado.LineasLeidas);
        Assert.Equal(
            [new LineaConError(3, "Monto no numérico: 'abc'.", "2026-11-01,A-001,Deposito,abc,mala"),
             new LineaConError(4, "Línea vacía.", "")],
            resultado.Errores);
        Assert.Equal(60.00m, Assert.Single(resultado.Totales).Neto);
    }

    [Fact]
    public void Procesar_ArchivoVacio_DevuelveUnErrorYNingunTotal()
    {
        // Arrange
        var lineas = Array.Empty<string>();

        // Act
        var resultado = ProcesadorTransacciones.Procesar(lineas);

        // Assert
        Assert.Empty(resultado.Totales);
        Assert.Equal(0, resultado.LineasLeidas);
        var error = Assert.Single(resultado.Errores);
        Assert.Equal(1, error.NumeroLinea);
        Assert.Equal("El archivo está vacío: falta el encabezado.", error.Motivo);
    }

    [Fact]
    public void Procesar_SoloEncabezado_NoDevuelveTotalesNiErrores()
    {
        // Arrange
        string[] lineas = [Encabezado];

        // Act
        var resultado = ProcesadorTransacciones.Procesar(lineas);

        // Assert
        Assert.Empty(resultado.Totales);
        Assert.Empty(resultado.Errores);
        Assert.Equal(0, resultado.LineasLeidas);
        Assert.Equal(0, resultado.TransaccionesValidas);
    }

    [Fact]
    public void Procesar_EncabezadoDistinto_LoAnotaComoErrorYProcesaLoDemas()
    {
        // Arrange
        string[] lineas = ["Date,Account,Type,Amount,Description", "2026-11-01,A-001,Deposito,10.00,ok"];

        // Act
        var resultado = ProcesadorTransacciones.Procesar(lineas);

        // Assert
        var error = Assert.Single(resultado.Errores);
        Assert.Equal(1, error.NumeroLinea);
        Assert.StartsWith("Encabezado inesperado", error.Motivo);
        Assert.Equal(1, resultado.TransaccionesValidas);
    }

    [Fact]
    public void ProcesarArchivo_ArchivoDeEjemplo_Devuelve18ValidasY12LineasMalas()
    {
        // Arrange
        var ruta = Path.Combine(AppContext.BaseDirectory, "datos", "transacciones.csv");

        // Act
        var resultado = ProcesadorTransacciones.ProcesarArchivo(ruta);

        // Assert
        Assert.Equal(30, resultado.LineasLeidas);
        Assert.Equal(18, resultado.TransaccionesValidas);
        Assert.Equal([7, 8, 10, 12, 13, 14, 15, 17, 20, 22, 24, 25], resultado.Errores.Select(e => e.NumeroLinea));

        var porCuenta = resultado.Totales.ToDictionary(t => t.Cuenta);
        Assert.Equal((7, 28_750.00m, 3_650.75m, 25_099.25m), Fila(porCuenta["1000000001"]));
        Assert.Equal((3, 10_500.50m, 500.25m, 10_000.25m), Fila(porCuenta["1000000002"]));
        Assert.Equal((5, 127_500.00m, 25_150.00m, 102_350.00m), Fila(porCuenta["1000000003"]));
        Assert.Equal((3, 15_000.00m, 3_500.00m, 11_500.00m), Fila(porCuenta["1000000004"]));
    }

    [Fact]
    public void EscribirReportes_CarpetaTemporal_CreaLosDosArchivosEnUtf8ConBom()
    {
        // Arrange
        var resultado = ProcesadorTransacciones.Procesar(
            [Encabezado, "2026-11-01,A-001,Deposito,1500.5,Depósito", "2026-11-02,A-001,Retiro,0,cero"]);

        // Act
        ProcesadorTransacciones.EscribirReportes(resultado, _carpetaTemporal);   // la carpeta no existe: la crea

        // Assert
        var totales = Path.Combine(_carpetaTemporal, ProcesadorTransacciones.ArchivoTotales);
        var errores = Path.Combine(_carpetaTemporal, ProcesadorTransacciones.ArchivoErrores);
        Assert.Equal([0xEF, 0xBB, 0xBF], File.ReadAllBytes(totales).Take(3));
        Assert.Equal([0xEF, 0xBB, 0xBF], File.ReadAllBytes(errores).Take(3));
        Assert.Equal(["Cuenta,Cantidad,Depósitos,Retiros,Neto", "A-001,1,1500.50,0.00,1500.50"], File.ReadAllLines(totales, Encoding.UTF8));
        Assert.Equal(
            ["Línea,Motivo,Contenido", "3,El monto debe ser mayor que cero (llegó 0).,\"2026-11-02,A-001,Retiro,0,cero\""],
            File.ReadAllLines(errores, Encoding.UTF8));
    }

    [Fact]
    public void EscribirReportes_ContenidoConComillasYComas_SeLeeIgualAlVolverADividirlo()
    {
        // Arrange
        const string lineaMala = "2026-11-01,A-001,Deposito,\"1500,50\",\"Cheque \"\"devuelto\"\"\"";
        var resultado = ProcesadorTransacciones.Procesar([Encabezado, lineaMala]);

        // Act
        ProcesadorTransacciones.EscribirReportes(resultado, _carpetaTemporal);

        // Assert
        var filaError = File.ReadAllLines(Path.Combine(_carpetaTemporal, ProcesadorTransacciones.ArchivoErrores), Encoding.UTF8)[1];
        Assert.True(LectorCsv.TryDividir(filaError, out var campos));
        Assert.Equal(["2", "Monto no numérico: '1500,50'.", lineaMala], campos);
    }

    [Fact]
    public void EscribirReportes_ArchivoYaExiste_LoReemplaza()
    {
        // Arrange
        Directory.CreateDirectory(_carpetaTemporal);
        var totales = Path.Combine(_carpetaTemporal, ProcesadorTransacciones.ArchivoTotales);
        File.WriteAllText(totales, "contenido viejo\nque debe desaparecer\nlínea 3\n");
        var resultado = ProcesadorTransacciones.Procesar([Encabezado]);

        // Act
        ProcesadorTransacciones.EscribirReportes(resultado, _carpetaTemporal);

        // Assert
        Assert.Equal(["Cuenta,Cantidad,Depósitos,Retiros,Neto"], File.ReadAllLines(totales, Encoding.UTF8));
    }

    private static (int, decimal, decimal, decimal) Fila(TotalCuenta t) => (t.Cantidad, t.Depositos, t.Retiros, t.Neto);
}
