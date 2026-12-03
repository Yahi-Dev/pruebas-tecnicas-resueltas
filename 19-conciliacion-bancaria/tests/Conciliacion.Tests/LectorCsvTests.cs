// PARA USAR ESTE ARCHIVO
// Qué hace: tests del lector: línea válida, comillas con coma, cada tipo de línea mala y los archivos de ejemplo.
// Dónde va: tests/Conciliacion.Tests/
// VA CONECTADO CON: datos/*.csv (llegan a la carpeta de salida por el proyecto de consola).

using Conciliacion;
using FluentAssertions;

namespace Conciliacion.Tests;

public class LectorCsvTests
{
    private const string Encabezado = "Fecha,Referencia,Descripcion,Monto";

    [Fact]
    public void Leer_LineaValida_DevuelveElMovimiento()
    {
        var lectura = LectorCsv.Leer([Encabezado, "2026-11-02,DEP-1001,Depósito cliente,25000.50"]);

        lectura.Errores.Should().BeEmpty();
        lectura.Movimientos.Should().ContainSingle()
            .Which.Should().Be(new Movimiento(2, new DateOnly(2026, 11, 2), "DEP-1001", "Depósito cliente", 25_000.50m));
    }

    [Fact]
    public void Leer_MontoNegativoYReferenciaVacia_LosAcepta()
    {
        var movimiento = LectorCsv.Leer([Encabezado, "2026-11-15,,Comisión,-350.00"]).Movimientos.Single();

        movimiento.Monto.Should().Be(-350m);
        movimiento.TieneReferencia.Should().BeFalse();
    }

    [Fact]
    public void Leer_DescripcionEntreComillasConComa_EsUnSoloCampo()
    {
        var movimiento = LectorCsv.Leer([Encabezado, "2026-11-05,PAG-4001,\"Pago a proveedor, factura 88\",-15750.50"]).Movimientos.Single();

        movimiento.Descripcion.Should().Be("Pago a proveedor, factura 88");
        movimiento.Monto.Should().Be(-15_750.50m);
    }

    [Theory]
    [InlineData("2026-13-01,REF-1,Mes 13,10.00", "Fecha inválida: '2026-13-01'.")]
    [InlineData("02/11/2026,REF-1,Otro formato,10.00", "Fecha inválida: '02/11/2026'.")]
    [InlineData("2026-11-01,REF-1,Letras,abc", "Monto inválido: 'abc'.")]
    [InlineData("2026-11-01,REF-1,Coma decimal,10,50", "Se esperaban 4 columnas y hay 5.")]
    [InlineData("2026-11-01,REF-1,10.00", "Se esperaban 4 columnas y hay 3.")]
    public void Leer_LineaMala_LaGuardaComoErrorYSigue(string lineaMala, string motivo)
    {
        var lectura = LectorCsv.Leer([Encabezado, lineaMala, "2026-11-02,REF-2,Buena,5.00"]);

        lectura.Errores.Should().ContainSingle().Which.Should().Be(new ErrorLectura(2, motivo, lineaMala));
        lectura.Movimientos.Should().ContainSingle().Which.Referencia.Should().Be("REF-2");
    }

    [Fact]
    public void Leer_SoloEncabezadoYLineasVacias_NoDevuelveNada()
    {
        var lectura = LectorCsv.Leer([Encabezado, "", "   "]);

        lectura.Movimientos.Should().BeEmpty();
        lectura.Errores.Should().BeEmpty();
    }

    [Fact]
    public void DividirCampos_ComillasDobladas_SonUnaComilla()
    {
        LectorCsv.DividirCampos("a,\"dijo \"\"hola\"\"\",c").Should().Equal("a", "dijo \"hola\"", "c");
    }

    [Fact]
    public void Leer_ArchivosDeEjemplo_LeeLosValidosYReportaLosMalos()
    {
        var banco = LectorCsv.Leer(Path.Combine(AppContext.BaseDirectory, "datos", "extracto-banco.csv"));
        var registros = LectorCsv.Leer(Path.Combine(AppContext.BaseDirectory, "datos", "registros-internos.csv"));

        banco.Movimientos.Should().HaveCount(15);
        banco.Errores.Should().ContainSingle().Which.Linea.Should().Be(16);       // 2026-11-31
        registros.Movimientos.Should().HaveCount(14);
        registros.Errores.Should().ContainSingle().Which.Linea.Should().Be(10);   // "mil quinientos"
    }
}
