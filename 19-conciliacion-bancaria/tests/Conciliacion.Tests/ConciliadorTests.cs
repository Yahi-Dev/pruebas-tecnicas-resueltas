// PARA USAR ESTE ARCHIVO
// Qué hace: tests de cada regla del cruce con listas chicas armadas en el test, y el resultado completo con los
//           archivos de ejemplo (cantidades y montos calculados a mano).
// Dónde va: tests/Conciliacion.Tests/

using System.Globalization;
using Conciliacion;
using FluentAssertions;

namespace Conciliacion.Tests;

public class ConciliadorTests
{
    private static Movimiento Mov(int linea, string fecha, string referencia, decimal monto) =>
        new(linea, DateOnly.ParseExact(fecha, "yyyy-MM-dd", CultureInfo.InvariantCulture), referencia, "Movimiento de prueba", monto);

    [Fact]
    public void Conciliar_MismaReferenciaYMismoMonto_QuedaConciliada()
    {
        var resultado = Conciliador.Conciliar([Mov(2, "2026-11-02", "DEP-1", 100m)], [Mov(2, "2026-11-02", "DEP-1", 100m)]);

        resultado.Partidas.Should().ContainSingle().Which.Should().Match<Partida>(p =>
            p.Estado == EstadoPartida.Conciliada && p.Diferencia == 0m && p.Detalle == "");
        resultado.TodoConciliado.Should().BeTrue();
    }

    [Fact]
    public void Conciliar_MismaReferenciaYFechaDistinta_ConciliaConUnaNota()
    {
        var resultado = Conciliador.Conciliar([Mov(2, "2026-11-25", "TRF-1", 300m)], [Mov(2, "2026-11-21", "TRF-1", 300m)]);

        resultado.Partidas.Single().Should().Match<Partida>(p =>
            p.Estado == EstadoPartida.Conciliada && p.Detalle == "Fechas con 4 días de diferencia.");
    }

    [Fact]
    public void Conciliar_MismaReferenciaYMontoDistinto_DiferenciaEsBancoMenosRegistros()
    {
        var resultado = Conciliador.Conciliar([Mov(2, "2026-11-10", "TRF-2", 9_800m)], [Mov(2, "2026-11-10", "TRF-2", 9_500m)]);

        resultado.Partidas.Single().Should().Match<Partida>(p =>
            p.Estado == EstadoPartida.DiferenciaDeMonto && p.Diferencia == 300m);
    }

    [Fact]
    public void Conciliar_ReferenciaConOtrasMayusculas_IgualCruza()
    {
        var resultado = Conciliador.Conciliar([Mov(2, "2026-11-02", "dep-1", 100m)], [Mov(2, "2026-11-02", "DEP-1", 100m)]);

        resultado.Partidas.Single().Estado.Should().Be(EstadoPartida.Conciliada);
    }

    [Fact]
    public void Conciliar_MovimientoEnUnSoloLado_SaleComoSoloEnBancoOSoloEnRegistros()
    {
        var resultado = Conciliador.Conciliar(
            [Mov(2, "2026-11-15", "", -350m)],              // comisión que la empresa no registró
            [Mov(2, "2026-11-27", "CHQ-3", -3_200m)]);      // cheque que el banco todavía no pagó

        resultado.Partidas.Should().HaveCount(2);
        resultado.Partidas.Should().Contain(p => p.Estado == EstadoPartida.SoloEnBanco && p.Diferencia == -350m);
        resultado.Partidas.Should().Contain(p => p.Estado == EstadoPartida.SoloEnRegistros && p.Diferencia == 3_200m);
        resultado.Cuadra.Should().BeTrue();
    }

    [Fact]
    public void Conciliar_ReferenciaRepetidaEnElBanco_LaSegundaEsDuplicada()
    {
        var resultado = Conciliador.Conciliar(
            [Mov(2, "2026-11-20", "DEP-3", 7_500m), Mov(3, "2026-11-20", "DEP-3", 7_500m)],
            [Mov(2, "2026-11-20", "DEP-3", 7_500m)]);

        resultado.Partidas.Select(p => p.Estado).Should().Equal(EstadoPartida.Conciliada, EstadoPartida.Duplicada);
        resultado.Partidas[1].Banco!.Linea.Should().Be(3);
        resultado.Partidas[1].Diferencia.Should().Be(7_500m);
    }

    [Theory]
    [InlineData("2026-11-15", true)]
    [InlineData("2026-11-12", true)]    // 3 días: dentro de la tolerancia
    [InlineData("2026-11-11", false)]   // 4 días: fuera
    public void Conciliar_SinReferencia_CruzaPorMontoSoloDentroDeLaTolerancia(string fechaRegistro, bool cruza)
    {
        var resultado = Conciliador.Conciliar([Mov(2, "2026-11-15", "", -1_200m)], [Mov(2, fechaRegistro, "", -1_200m)]);

        if (cruza)
            resultado.Partidas.Single().Estado.Should().Be(EstadoPartida.ConciliadaSinReferencia);
        else
            resultado.Partidas.Select(p => p.Estado).Should().Equal(EstadoPartida.SoloEnBanco, EstadoPartida.SoloEnRegistros);
    }

    [Fact]
    public void Conciliar_SinReferenciaConVariosCandidatos_EligeLaFechaMasCercana()
    {
        var resultado = Conciliador.Conciliar(
            [Mov(2, "2026-11-15", "", 500m)],
            [Mov(2, "2026-11-13", "", 500m), Mov(3, "2026-11-16", "", 500m)]);

        resultado.Partidas.Single(p => p.Estado == EstadoPartida.ConciliadaSinReferencia).Registro!.Linea.Should().Be(3);
        resultado.Partidas.Single(p => p.Estado == EstadoPartida.SoloEnRegistros).Registro!.Linea.Should().Be(2);
    }

    [Fact]
    public void Conciliar_ListasVacias_NoHayPartidasYCuadra()
    {
        var resultado = Conciliador.Conciliar([], []);

        resultado.Partidas.Should().BeEmpty();
        resultado.TodoConciliado.Should().BeTrue();
        resultado.Cuadra.Should().BeTrue();
    }

    [Fact]
    public void Conciliar_ArchivosDeEjemplo_ClasificaCadaMovimientoYCuadra()
    {
        var banco = LectorCsv.Leer(Path.Combine(AppContext.BaseDirectory, "datos", "extracto-banco.csv")).Movimientos;
        var registros = LectorCsv.Leer(Path.Combine(AppContext.BaseDirectory, "datos", "registros-internos.csv")).Movimientos;

        var resultado = Conciliador.Conciliar(banco, registros);

        resultado.Resumen().Should().Equal(
            new ResumenEstado(EstadoPartida.Conciliada, 9, 0m),
            new ResumenEstado(EstadoPartida.ConciliadaSinReferencia, 1, 0m),
            new ResumenEstado(EstadoPartida.DiferenciaDeMonto, 1, 300m),
            new ResumenEstado(EstadoPartida.SoloEnBanco, 3, 1_835.40m),
            new ResumenEstado(EstadoPartida.SoloEnRegistros, 3, 43_200m),
            new ResumenEstado(EstadoPartida.Duplicada, 1, 7_500m));
        resultado.TotalBanco.Should().Be(76_454.15m);
        resultado.TotalRegistros.Should().Be(23_618.75m);
        resultado.DiferenciaTotal.Should().Be(52_835.40m);
        resultado.Cuadra.Should().BeTrue();
        resultado.TodoConciliado.Should().BeFalse();
    }
}
