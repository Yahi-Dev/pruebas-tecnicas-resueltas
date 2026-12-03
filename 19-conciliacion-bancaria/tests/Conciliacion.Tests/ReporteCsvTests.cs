// PARA USAR ESTE ARCHIVO
// Qué hace: tests del reporte: encabezado, una fila por partida, comillas cuando hace falta y el BOM para Excel.
//           Escribe en una carpeta temporal que se borra al final.
// Dónde va: tests/Conciliacion.Tests/

using System.Text;
using Conciliacion;
using FluentAssertions;

namespace Conciliacion.Tests;

public sealed class ReporteCsvTests : IDisposable
{
    private readonly string _carpeta = Path.Combine(Path.GetTempPath(), $"conciliacion-{Guid.NewGuid():N}");

    public void Dispose()
    {
        if (Directory.Exists(_carpeta))
            Directory.Delete(_carpeta, recursive: true);
    }

    private static ResultadoConciliacion Ejemplo() => Conciliador.Conciliar(
        [new Movimiento(2, new DateOnly(2026, 11, 10), "TRF-2", "Transferencia", 9_800m)],
        [new Movimiento(2, new DateOnly(2026, 11, 10), "TRF-2", "Cobro", 9_500m),
         new Movimiento(3, new DateOnly(2026, 11, 27), "CHQ-3", "Cheque", -3_200m)]);

    [Fact]
    public void EscribirPartidas_EscribeEncabezadoYUnaFilaPorPartida()
    {
        var ruta = Path.Combine(_carpeta, "reporte.csv");

        ReporteCsv.EscribirPartidas(Ejemplo(), ruta);

        File.ReadAllLines(ruta).Should().Equal(
            "Estado,Referencia,FechaBanco,MontoBanco,FechaRegistro,MontoRegistro,Diferencia,Detalle",
            "DiferenciaDeMonto,TRF-2,2026-11-10,9800.00,2026-11-10,9500.00,300.00,\"Banco 9,800.00 y registros 9,500.00.\"",
            "SoloEnRegistros,CHQ-3,,,2026-11-27,-3200.00,3200.00,No aparece en el extracto del banco.");
    }

    [Fact]
    public void EscribirPartidas_EmpiezaConElBomDeUtf8()
    {
        var ruta = Path.Combine(_carpeta, "reporte.csv");

        ReporteCsv.EscribirPartidas(Ejemplo(), ruta);

        File.ReadAllBytes(ruta).Take(3).Should().Equal(Encoding.UTF8.GetPreamble());
    }

    [Fact]
    public void EscribirErrores_UnaFilaPorLineaMala()
    {
        var ruta = Path.Combine(_carpeta, "errores.csv");

        ReporteCsv.EscribirErrores([("banco.csv", new ErrorLectura(16, "Fecha inválida: '2026-11-31'.", "2026-11-31,DEP-9,X,1"))], ruta);

        File.ReadAllLines(ruta).Should().Equal(
            "Archivo,Linea,Motivo,Contenido",
            "banco.csv,16,Fecha inválida: '2026-11-31'.,\"2026-11-31,DEP-9,X,1\"");
    }
}
