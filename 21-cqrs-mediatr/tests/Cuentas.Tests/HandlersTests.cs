// PARA USAR ESTE ARCHIVO
// Qué hace: tests de cada handler por separado, sin MediatR ni HTTP: se crea el handler con un DbContext sobre
//           SQLite en memoria y se llama a Handle. Así se prueba la lógica sola.
// Dónde va: tests/Cuentas.Tests/

using Cuentas.Api.Comun;
using Cuentas.Api.Cuentas;
using Cuentas.Api.Datos;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace Cuentas.Tests;

public sealed class HandlersTests : IDisposable
{
    private readonly BaseDePrueba _base = new();

    public void Dispose() => _base.Dispose();

    private async Task<TRespuesta> EjecutarAsync<TRespuesta>(Func<AppDbContext, Task<TRespuesta>> accion)
    {
        await using var db = _base.Crear();
        return await accion(db);
    }

    [Fact]
    public async Task AbrirCuenta_ConDepositoInicial_TomaElNumeroSiguienteYRegistraElDeposito()
    {
        var cuenta = await EjecutarAsync(db =>
            new AbrirCuentaHandler(db).Handle(new AbrirCuentaCommand("  Rosa Castillo ", TipoCuenta.Ahorro, 500m), CancellationToken.None));

        cuenta.Should().BeEquivalentTo(new { Numero = "1000000004", Titular = "Rosa Castillo", Saldo = 500m });
        var movimientos = await EjecutarAsync(db => db.Movimientos.Where(m => m.CuentaId == cuenta.Id).ToListAsync());
        movimientos.Should().ContainSingle().Which.Should().BeEquivalentTo(new { Tipo = TipoMovimiento.Deposito, Monto = 500m, SaldoDespues = 500m });
    }

    [Fact]
    public async Task AbrirCuenta_SinDepositoInicial_NoRegistraMovimientos()
    {
        var cuenta = await EjecutarAsync(db =>
            new AbrirCuentaHandler(db).Handle(new AbrirCuentaCommand("Rosa Castillo", TipoCuenta.Ahorro, 0m), CancellationToken.None));

        (await EjecutarAsync(db => db.Movimientos.CountAsync(m => m.CuentaId == cuenta.Id))).Should().Be(0);
    }

    [Fact]
    public async Task Depositar_CuentaExistente_SumaAlSaldoYGuardaElSaldoResultante()
    {
        var cuenta = await EjecutarAsync(db =>
            new DepositarHandler(db).Handle(new DepositarCommand(2, 1_499.50m, "Depósito en ventanilla"), CancellationToken.None));

        cuenta.Saldo.Should().Be(9_999.50m);   // 8,500.00 + 1,499.50
        var ultimo = await EjecutarAsync(db => db.Movimientos.OrderByDescending(m => m.Id).FirstAsync());
        ultimo.Should().BeEquivalentTo(new { CuentaId = 2, Tipo = TipoMovimiento.Deposito, Monto = 1_499.50m, SaldoDespues = 9_999.50m });
    }

    [Fact]
    public async Task Depositar_CuentaQueNoExiste_LanzaNoEncontrado()
    {
        var accion = () => EjecutarAsync(db =>
            new DepositarHandler(db).Handle(new DepositarCommand(999, 100m, null), CancellationToken.None));

        await accion.Should().ThrowAsync<NoEncontradoException>().WithMessage("No existe la cuenta 999.");
    }

    [Fact]
    public async Task Retirar_TodoElSaldo_DejaLaCuentaEnCero()
    {
        var cuenta = await EjecutarAsync(db =>
            new RetirarHandler(db).Handle(new RetirarCommand(3, 1_200m, null), CancellationToken.None));

        cuenta.Saldo.Should().Be(0m);
    }

    [Fact]
    public async Task Retirar_MasQueElSaldo_LanzaReglaDeNegocioYNoCambiaNada()
    {
        var accion = () => EjecutarAsync(db =>
            new RetirarHandler(db).Handle(new RetirarCommand(3, 1_200.01m, null), CancellationToken.None));

        await accion.Should().ThrowAsync<ReglaDeNegocioException>()
            .WithMessage("Saldo insuficiente en la cuenta 1000000003. Disponible: 1,200.00, solicitado: 1,200.01.");
        (await EjecutarAsync(db => db.Cuentas.SingleAsync(c => c.Id == 3))).Saldo.Should().Be(1_200m);
        (await EjecutarAsync(db => db.Movimientos.CountAsync(m => m.CuentaId == 3))).Should().Be(1);
    }

    [Fact]
    public async Task ObtenerCuenta_ConVariosMovimientos_LosDevuelveDelMasRecienteAlMasViejo()
    {
        await EjecutarAsync(db => new DepositarHandler(db).Handle(new DepositarCommand(1, 100m, "Primero"), CancellationToken.None));
        await EjecutarAsync(db => new RetirarHandler(db).Handle(new RetirarCommand(1, 40m, "Segundo"), CancellationToken.None));

        var detalle = await EjecutarAsync(db => new ObtenerCuentaHandler(db).Handle(new ObtenerCuentaQuery(1), CancellationToken.None));

        detalle.Saldo.Should().Be(25_060m);
        detalle.UltimosMovimientos.Select(m => m.Descripcion).Should().Equal("Segundo", "Primero", "Depósito de apertura");
        detalle.UltimosMovimientos.Select(m => m.SaldoDespues).Should().Equal(25_060m, 25_100m, 25_000m);
    }

    [Fact]
    public async Task ObtenerCuenta_QueNoExiste_LanzaNoEncontrado()
    {
        var accion = () => EjecutarAsync(db => new ObtenerCuentaHandler(db).Handle(new ObtenerCuentaQuery(999), CancellationToken.None));

        await accion.Should().ThrowAsync<NoEncontradoException>();
    }

    [Fact]
    public async Task ListarCuentas_FiltroPorTitular_NoDistingueMayusculas()
    {
        var pagina = await EjecutarAsync(db =>
            new ListarCuentasHandler(db).Handle(new ListarCuentasQuery { Titular = "ANA" }, CancellationToken.None));

        pagina.Total.Should().Be(2);
        pagina.Elementos.Select(c => c.Titular).Should().Equal("Ana Martínez", "Ana Peña");
    }

    [Fact]
    public async Task ListarCuentas_Pagina2DeTamano2_DevuelveSoloLaTercera()
    {
        var pagina = await EjecutarAsync(db =>
            new ListarCuentasHandler(db).Handle(new ListarCuentasQuery { Pagina = 2, TamanoPagina = 2 }, CancellationToken.None));

        pagina.Total.Should().Be(3);
        pagina.Elementos.Should().ContainSingle().Which.Numero.Should().Be("1000000003");
    }
}
