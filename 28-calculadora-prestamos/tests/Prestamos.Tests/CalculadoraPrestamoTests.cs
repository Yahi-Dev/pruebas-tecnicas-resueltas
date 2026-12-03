// PARA USAR ESTE ARCHIVO
// Qué hace: tests de la calculadora: valor de control (8,884.88 y última 8,884.85), cuotas conocidas,
//           suma de capitales = monto, balance final 0, tasa 0, plazo 1, montos grandes, fechas, validaciones,
//           redondeo AwayFromZero vs bancario, potencia y por qué decimal y no double.
// Dónde va: tests/Prestamos.Tests/
// Depende de: xUnit y el proyecto Prestamos (ProjectReference en el .csproj).
// VA CONECTADO CON: src/Prestamos/CalculadoraPrestamo.cs.

namespace Prestamos.Tests;

public class CalculadoraPrestamoTests
{
    [Fact]
    public void Calcular_ValorDeControl_Cuota8884_88YUltimaCuota8884_85()
    {
        // Arrange: el mismo préstamo PR-0001 del proyecto 11 (04-datos-y-consultas.sql).
        const decimal monto = 100_000m;

        // Act
        var resultado = CalculadoraPrestamo.Calcular(monto, tasaAnual: 12m, plazoMeses: 12);

        // Assert
        Assert.Equal(8_884.88m, resultado.CuotaMensual);
        Assert.Equal(12, resultado.Tabla.Count);
        Assert.Equal(new CuotaAmortizacion(1, null, 8_884.88m, 1_000.00m, 7_884.88m, 92_115.12m), resultado.Tabla[0]);
        Assert.Equal(new CuotaAmortizacion(2, null, 8_884.88m, 921.15m, 7_963.73m, 84_151.39m), resultado.Tabla[1]);
        Assert.Equal(new CuotaAmortizacion(12, null, 8_884.85m, 87.97m, 8_796.88m, 0m), resultado.Tabla[11]);
        Assert.All(resultado.Tabla.Take(11), fila => Assert.Equal(8_884.88m, fila.Cuota));
        Assert.Equal(6_618.53m, resultado.TotalIntereses);
        Assert.Equal(106_618.53m, resultado.TotalPagado);
    }

    [Theory]
    [InlineData(100_000, 12, 12, 8_884.88)]       // valor de control
    [InlineData(100_000, 9, 360, 804.62)]         // hipoteca clásica a 30 años
    [InlineData(200_000, 6, 360, 1_199.10)]
    [InlineData(850_000, 14.5, 60, 19_999.04)]    // PR-0002 del proyecto 11
    [InlineData(1_000, 24, 6, 178.53)]
    [InlineData(250_000, 13.75, 48, 6_800.31)]
    [InlineData(50_000, 18, 1, 50_750.00)]        // un mes: monto + un mes de interés
    [InlineData(12_000, 0, 12, 1_000.00)]         // tasa 0: monto / plazo
    public void CalcularCuota_PrestamosConocidos_DevuelveLaCuotaRedondeada(decimal monto, decimal tasaAnual, int plazo, decimal esperada)
    {
        // Arrange: casos en InlineData (verificados aparte con 50 dígitos de precisión)

        // Act
        var cuota = CalculadoraPrestamo.CalcularCuota(monto, tasaAnual, plazo);

        // Assert
        Assert.Equal(esperada, cuota);
    }

    [Theory]
    [InlineData(100_000, 12, 12)]
    [InlineData(850_000, 14.5, 60)]
    [InlineData(1_000, 24, 6)]
    [InlineData(10_000, 0, 3)]
    [InlineData(99_999.99, 17.3, 37)]
    [InlineData(5_000_000, 9, 360)]
    [InlineData(1_000_000_000, 9, 360)]
    [InlineData(100, 0, 360)]                    // monto chico y plazo largo: termina antes (ver test de abajo)
    public void Calcular_VariosPrestamos_SumaDeCapitalesEsElMontoYElBalanceTerminaEnCero(decimal monto, decimal tasaAnual, int plazo)
    {
        // Arrange: casos en InlineData

        // Act
        var resultado = CalculadoraPrestamo.Calcular(monto, tasaAnual, plazo);

        // Assert
        Assert.Equal(monto, resultado.Tabla.Sum(c => c.Capital));
        Assert.Equal(0m, resultado.Tabla[^1].Balance);
        Assert.All(resultado.Tabla, fila => Assert.True(fila.Balance >= 0 && fila.Capital >= 0));
        Assert.All(resultado.Tabla, fila => Assert.Equal(fila.Cuota, fila.Interes + fila.Capital));
        Assert.All(resultado.Tabla, fila => Assert.Equal(fila.Interes, decimal.Round(fila.Interes, 2)));
        Assert.Equal(monto + resultado.TotalIntereses, resultado.TotalPagado);
    }

    [Fact]
    public void Calcular_TasaCero_CuotaEsMontoEntrePlazoYLaUltimaAjustaLosCentavos()
    {
        // Arrange: 10,000 / 3 = 3,333.333...
        const decimal monto = 10_000m;

        // Act
        var resultado = CalculadoraPrestamo.Calcular(monto, 0m, 3);

        // Assert
        Assert.Equal(3_333.33m, resultado.CuotaMensual);
        Assert.Equal([3_333.33m, 3_333.33m, 3_333.34m], resultado.Tabla.Select(c => c.Cuota));
        Assert.All(resultado.Tabla, fila => Assert.Equal(0m, fila.Interes));
        Assert.Equal(0m, resultado.TotalIntereses);
    }

    [Fact]
    public void Calcular_PlazoDeUnMes_UnaSolaCuotaConTodoElCapitalMasElInteres()
    {
        // Arrange
        const decimal monto = 50_000m;

        // Act
        var resultado = CalculadoraPrestamo.Calcular(monto, 18m, 1);

        // Assert: 18 % anual = 1.5 % mensual = 750.
        var unica = Assert.Single(resultado.Tabla);
        Assert.Equal(new CuotaAmortizacion(1, null, 50_750m, 750m, 50_000m, 0m), unica);
    }

    [Fact]
    public void Calcular_MontoGrande_NoPierdeNingunCentavo()
    {
        // Arrange: mil millones a 30 años.
        const decimal monto = 1_000_000_000m;

        // Act
        var resultado = CalculadoraPrestamo.Calcular(monto, 9m, 360);

        // Assert
        Assert.Equal(8_046_226.17m, resultado.CuotaMensual);
        Assert.Equal(360, resultado.Tabla.Count);
        Assert.Equal(monto, resultado.Tabla.Sum(c => c.Capital));
        Assert.Equal(0m, resultado.Tabla[^1].Balance);
    }

    [Fact]
    public void Calcular_MontoChicoYPlazoLargo_TerminaAntesSinBalanceNegativo()
    {
        // Arrange: 100 / 360 = 0.2777... -> cuota 0.28; 357 cuotas ya pagan 99.96.
        const decimal monto = 100m;

        // Act
        var resultado = CalculadoraPrestamo.Calcular(monto, 0m, 360);

        // Assert
        Assert.Equal(358, resultado.Tabla.Count);
        Assert.Equal(new CuotaAmortizacion(358, null, 0.04m, 0m, 0.04m, 0m), resultado.Tabla[^1]);
    }

    [Fact]
    public void Calcular_ConFechaDeInicio_CadaCuotaVenceUnMesDespuesYRespetaElFinDeMes()
    {
        // Arrange: desembolso un 31 de enero.
        var inicio = new DateOnly(2026, 1, 31);

        // Act
        var fechas = CalculadoraPrestamo.Calcular(30_000m, 12m, 4, inicio).Tabla.Select(c => c.FechaPago);

        // Assert: febrero no tiene 31 (28); marzo vuelve a 31 porque se cuenta desde el inicio.
        Assert.Equal([new DateOnly(2026, 2, 28), new DateOnly(2026, 3, 31), new DateOnly(2026, 4, 30), new DateOnly(2026, 5, 31)], fechas);
    }

    [Fact]
    public void Calcular_SinFechaDeInicio_LasFechasSonNull()
    {
        // Arrange + Act
        var resultado = CalculadoraPrestamo.Calcular(10_000m, 12m, 3);

        // Assert
        Assert.All(resultado.Tabla, fila => Assert.Null(fila.FechaPago));
    }

    [Theory]
    [InlineData(0, 12, 12, "monto")]
    [InlineData(-1_000, 12, 12, "monto")]
    [InlineData(10_000, -0.5, 12, "tasaAnual")]
    [InlineData(10_000, 100.01, 12, "tasaAnual")]
    [InlineData(10_000, 12, 0, "plazoMeses")]
    [InlineData(10_000, 12, 361, "plazoMeses")]
    public void Calcular_DatosFueraDeRango_LanzaArgumentOutOfRangeConElCampo(decimal monto, decimal tasaAnual, int plazo, string campo)
    {
        // Arrange: casos en InlineData

        // Act
        var excepcion = Assert.Throws<ArgumentOutOfRangeException>(() => CalculadoraPrestamo.Calcular(monto, tasaAnual, plazo));

        // Assert
        Assert.Equal(campo, excepcion.ParamName);
    }

    [Fact]
    public void Validar_TodoMal_DevuelveUnErrorPorCampo()
    {
        // Arrange + Act
        var errores = CalculadoraPrestamo.Validar(0m, -1m, 0);

        // Assert
        Assert.Equal(["monto", "tasaAnual", "plazoMeses"], errores.Keys);
        Assert.Equal("El monto debe ser mayor que cero.", errores["monto"][0]);
    }

    [Theory]
    [InlineData(0.01, 0, 1)]          // los mínimos
    [InlineData(10_000, 100, 360)]    // los máximos
    public void Validar_EnLosLimites_NoDevuelveErrores(decimal monto, decimal tasaAnual, int plazo)
    {
        // Arrange: casos en InlineData

        // Act
        var errores = CalculadoraPrestamo.Validar(monto, tasaAnual, plazo);

        // Assert
        Assert.Empty(errores);
    }

    [Theory]
    [InlineData(2.345, 2.35, 2.34)]     // punto medio: AwayFromZero sube; el bancario va al par (4)
    [InlineData(0.125, 0.13, 0.12)]
    [InlineData(2.355, 2.36, 2.36)]     // aquí el par también es hacia arriba
    [InlineData(-2.345, -2.35, -2.34)]  // "lejos del cero" también en negativos
    [InlineData(921.1512, 921.15, 921.15)]
    public void Redondear_PuntoMedio_SubeComoEnElBancoYNoComoElRedondeoBancario(decimal valor, decimal conAwayFromZero, decimal porDefectoDeNet)
    {
        // Arrange: casos en InlineData

        // Act
        var nuestro = CalculadoraPrestamo.Redondear(valor);
        var porDefecto = Math.Round(valor, 2);   // MidpointRounding.ToEven

        // Assert
        Assert.Equal(conAwayFromZero, nuestro);
        Assert.Equal(porDefectoDeNet, porDefecto);
    }

    // OJO: [InlineData] no admite decimal: el literal llega como double y se corta a 15 dígitos
    //      (1.126825030131969720661201 llegaría como 1.12682503013197). Para valores exactos: TheoryData + [MemberData].
    public static readonly TheoryData<decimal, int, decimal> CasosPotencia = new()
    {
        { 2m, 10, 1_024m },
        { 1.01m, 12, 1.126825030131969720661201m },   // exacto: los 24 decimales caben en decimal
        { 7.5m, 0, 1m },
        { 0m, 5, 0m }
    };

    [Theory]
    [MemberData(nameof(CasosPotencia))]
    public void Potencia_VariosCasos_MultiplicaNVeces(decimal baseNumero, int exponente, decimal esperado)
    {
        // Arrange: casos en InlineData

        // Act
        var resultado = CalculadoraPrestamo.Potencia(baseNumero, exponente);

        // Assert
        Assert.Equal(esperado, resultado);
    }

    [Fact]
    public void DecimalVsDouble_SumarDiezCentavosYVeinteCentavos_SoloDecimalDaTreinta()
    {
        // Arrange
        double a = 0.1, b = 0.2;
        decimal c = 0.1m, d = 0.2m;

        // Act
        var conDouble = a + b;     // 0.30000000000000004
        var conDecimal = c + d;    // 0.3 exacto

        // Assert
        Assert.NotEqual(0.3, conDouble);
        Assert.Equal(0.3m, conDecimal);
    }
}
