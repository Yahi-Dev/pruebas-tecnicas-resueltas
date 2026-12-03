// PARA USAR ESTE ARCHIVO
// Qué hace: tests unitarios del cálculo (saldo inicial, saldo corrido, totales y bordes del período) y de las reglas del
//           rango de fechas, sin levantar la API.
// Dónde va: tests/Reportes.Tests/
// Depende de: DatosDePrueba.cs (los números esperados están calculados a mano allí).

using System.ComponentModel.DataAnnotations;
using System.Globalization;
using FluentAssertions;
using Reportes.Api.EstadosCuenta;

namespace Reportes.Tests;

public class EstadoCuentaServiceTests
{
    private readonly EstadoCuentaService _servicio = new(DatosDePrueba.Repositorio());

    [Fact]
    public void Generar_Enero_CalculaSaldoInicialSaldoCorridoYTotales()
    {
        // Act
        var estado = _servicio.Generar(DatosDePrueba.CuentaId, DatosDePrueba.Desde, DatosDePrueba.Hasta)!;

        // Assert
        estado.SaldoInicial.Should().Be(1_500m);
        estado.Movimientos.Select(m => m.Saldo).Should().Equal(1_300m, 2_550.50m, 2_250.25m);
        estado.TotalDebitos.Should().Be(500.25m);
        estado.TotalCreditos.Should().Be(1_250.50m);
        estado.SaldoFinal.Should().Be(2_250.25m);
        estado.SaldoFinal.Should().Be(estado.SaldoInicial - estado.TotalDebitos + estado.TotalCreditos);
    }

    [Fact]
    public void Generar_MovimientosEnLosBordes_IncluyeTodoElUltimoDiaYDejaFueraElDiaSiguiente()
    {
        // Act
        var estado = _servicio.Generar(DatosDePrueba.CuentaId, DatosDePrueba.Desde, DatosDePrueba.Hasta)!;

        // Assert: entran el 01/01 00:00:00 y el 31/01 23:59:59; el 01/02 00:00:00 no.
        estado.Movimientos.Select(m => m.Referencia).Should().Equal("REF002", "REF003", "REF004");
    }

    [Fact]
    public void Generar_PeriodoSinMovimientos_SaldoFinalIgualAlInicial()
    {
        // Act: en marzo no hay movimientos; el saldo inicial arrastra todo lo anterior.
        var estado = _servicio.Generar(DatosDePrueba.CuentaId, new DateOnly(2026, 3, 1), new DateOnly(2026, 3, 31))!;

        // Assert: 1,000 + 500 - 200 + 1,250.50 - 300.25 - 99 = 2,151.25
        estado.Movimientos.Should().BeEmpty();
        estado.SaldoInicial.Should().Be(2_151.25m);
        estado.SaldoFinal.Should().Be(estado.SaldoInicial);
        estado.TotalDebitos.Should().Be(0m);
        estado.TotalCreditos.Should().Be(0m);
    }

    [Fact]
    public void Generar_CuentaInexistente_DevuelveNull()
    {
        // Act
        var estado = _servicio.Generar(999, DatosDePrueba.Desde, DatosDePrueba.Hasta);

        // Assert
        estado.Should().BeNull();
    }

    [Theory]
    [InlineData("2026-01-01", "2026-01-31", true)]
    [InlineData("2026-01-31", "2026-01-31", true)]  // un solo día
    [InlineData("2026-01-01", "2026-12-31", true)]  // un año exacto
    [InlineData("2026-01-01", "2027-01-01", false)] // un año y un día
    [InlineData("2026-03-01", "2026-01-31", false)] // desde posterior a hasta
    [InlineData(null, "2026-01-31", false)]         // falta desde
    public void RangoFechas_Validar_AceptaPeriodosDeHastaUnAnio(string? desde, string? hasta, bool esperado)
    {
        // Arrange
        var rango = new RangoFechas { Desde = Leer(desde), Hasta = Leer(hasta) };

        // Act: lo mismo que hace MVC: primero los atributos ([Required]) y después Validate.
        var valido = Validator.TryValidateObject(rango, new ValidationContext(rango), [], validateAllProperties: true);

        // Assert
        valido.Should().Be(esperado);
    }

    private static DateOnly? Leer(string? fecha) =>
        fecha is null ? null : DateOnly.ParseExact(fecha, "yyyy-MM-dd", CultureInfo.InvariantCulture);
}
