// PARA USAR ESTE ARCHIVO
// Qué hace: tests de una línea de transacción: la válida (incluida la descripción con coma entre comillas)
//           y cada tipo de línea mala con su motivo.
// Dónde va: tests/ProcesadorCsv.Tests/
// Depende de: ParserTransaccion.

namespace ProcesadorCsv.Tests;

public class ParserTransaccionTests
{
    [Fact]
    public void TryParsear_LineaValida_DevuelveLaTransaccion()
    {
        // Arrange
        const string linea = "2026-11-01,1000000001,Deposito,25000.00,Depósito de nómina";

        // Act
        var ok = ParserTransaccion.TryParsear(linea, out var transaccion, out var motivo);

        // Assert
        Assert.True(ok);
        Assert.Null(motivo);
        Assert.Equal(new Transaccion(new DateTime(2026, 11, 1), "1000000001", TipoTransaccion.Deposito, 25_000.00m, "Depósito de nómina"), transaccion);
    }

    [Fact]
    public void TryParsear_DescripcionEntreComillasConComa_LaLeeCompleta()
    {
        // Arrange
        const string linea = "2026-11-05,1000000001,Retiro,1200.00,\"Pago, servicios\"";

        // Act
        var ok = ParserTransaccion.TryParsear(linea, out var transaccion, out _);

        // Assert
        Assert.True(ok);
        Assert.Equal("Pago, servicios", transaccion!.Descripcion);
        Assert.Equal(TipoTransaccion.Retiro, transaccion.Tipo);
    }

    [Theory]
    [InlineData(" 2026-11-01 , 1000000002 , RETIRO , 10.5 , con espacios ", TipoTransaccion.Retiro, 10.5)]
    [InlineData("2026-11-01,1000000002,depósito,0.01,", TipoTransaccion.Deposito, 0.01)]   // tilde, minúsculas y descripción vacía
    public void TryParsear_EspaciosMayusculasYTildes_SeAceptan(string linea, TipoTransaccion tipo, decimal monto)
    {
        // Arrange: casos en InlineData

        // Act
        var ok = ParserTransaccion.TryParsear(linea, out var transaccion, out _);

        // Assert
        Assert.True(ok);
        Assert.Equal(tipo, transaccion!.Tipo);
        Assert.Equal(monto, transaccion.Monto);
        Assert.Equal("1000000002", transaccion.Cuenta);
    }

    [Theory]
    [InlineData("", "Línea vacía.")]
    [InlineData("   ", "Línea vacía.")]
    [InlineData("2026-11-03,1000000002,Deposito,1500.00", "Se esperaban 5 campos y llegaron 4.")]
    [InlineData("2026-11-11,1000000004,Deposito,600.00,Reembolso,extra", "Se esperaban 5 campos y llegaron 6.")]
    [InlineData("2026-11-11,1000000002,Retiro,300.00,\"Comillas sin cerrar", "Comillas sin cerrar.")]
    [InlineData("2026-02-30,1000000001,Deposito,100.00,No existe", "Fecha inválida: '2026-02-30' (formato yyyy-MM-dd).")]
    [InlineData("07/11/2026,1000000002,Deposito,750.00,Otro formato", "Fecha inválida: '07/11/2026' (formato yyyy-MM-dd).")]
    [InlineData("2026-11-10,,Deposito,100.00,Sin cuenta", "La cuenta es obligatoria.")]
    [InlineData("2026-11-07,1000000003,Transferencia,500.00,X", "Tipo desconocido: 'Transferencia' (se espera Deposito o Retiro).")]
    [InlineData("2026-11-07,1000000003,1,500.00,Número en vez de tipo", "Tipo desconocido: '1' (se espera Deposito o Retiro).")]
    [InlineData("2026-11-04,1000000001,Retiro,abc,Cajero", "Monto no numérico: 'abc'.")]
    [InlineData("2026-11-09,1000000002,Deposito,\"1500,50\",Coma decimal", "Monto no numérico: '1500,50'.")]
    [InlineData("2026-11-09,1000000002,Deposito,,Sin monto", "Monto no numérico: ''.")]
    [InlineData("2026-11-05,1000000003,Deposito,-250.00,Ajuste", "El monto debe ser mayor que cero (llegó -250.00).")]
    [InlineData("2026-11-06,1000000002,Retiro,0,Retiro en cero", "El monto debe ser mayor que cero (llegó 0).")]
    public void TryParsear_LineaMala_DevuelveElMotivo(string linea, string motivoEsperado)
    {
        // Arrange: casos en InlineData

        // Act
        var ok = ParserTransaccion.TryParsear(linea, out var transaccion, out var motivo);

        // Assert
        Assert.False(ok);
        Assert.Null(transaccion);
        Assert.Equal(motivoEsperado, motivo);
    }
}
