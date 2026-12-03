// PARA USAR ESTE ARCHIVO
// Qué hace: tests de los casos de uso sin base de datos. Como Application solo conoce ICuentaRepository, se simula
//           con Moq. El dominio y los validadores van de verdad: son lógica propia y rápida, no se simulan.

using Cuentas.Application.Abstracciones;
using Cuentas.Application.Comun;
using Cuentas.Application.Cuentas;
using Cuentas.Domain.Comun;
using Cuentas.Domain.Cuentas;
using FluentAssertions;
using FluentValidation;
using Moq;

namespace Cuentas.Tests.Aplicacion;

public class CuentaServiceTests
{
    private static readonly DateTimeOffset Ahora = new(2026, 12, 3, 14, 0, 0, TimeSpan.Zero);

    private readonly Mock<ICuentaRepository> _repositorio = new();
    private readonly CuentaService _servicio;

    public CuentaServiceTests() =>
        _servicio = new CuentaService(_repositorio.Object, new AbrirCuentaValidator(), new OperacionValidator(), new RelojFijo(Ahora));

    private static Cuenta CuentaDeCarmen() => Cuenta.Abrir("1000000003", "Carmen Peña", TipoCuenta.Ahorro, 1_200m, Ahora.UtcDateTime);

    [Fact]
    public async Task AbrirAsync_DatosValidos_AgregaLaCuentaYGuardaUnaVez()
    {
        // Arrange
        _repositorio.Setup(r => r.UltimoNumeroAsync(It.IsAny<CancellationToken>())).ReturnsAsync("1000000003");

        // Act
        var creada = await _servicio.AbrirAsync(new AbrirCuentaDto("Pedro Almonte", TipoCuenta.Corriente, 1_500m));

        // Assert
        creada.Should().BeEquivalentTo(new { Numero = "1000000004", Titular = "Pedro Almonte", Tipo = TipoCuenta.Corriente, Saldo = 1_500m });
        _repositorio.Verify(r => r.Agregar(It.Is<Cuenta>(c => c.Numero == "1000000004" && c.FechaApertura == Ahora.UtcDateTime)), Times.Once);
        _repositorio.Verify(r => r.GuardarCambiosAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task AbrirAsync_BaseVacia_EmpiezaEnElNumero1000000001()
    {
        // Arrange
        _repositorio.Setup(r => r.UltimoNumeroAsync(It.IsAny<CancellationToken>())).ReturnsAsync((string?)null);

        // Act
        var creada = await _servicio.AbrirAsync(new AbrirCuentaDto("Pedro Almonte", TipoCuenta.Ahorro, 500m));

        // Assert
        creada.Numero.Should().Be("1000000001");
    }

    [Fact]
    public async Task AbrirAsync_DatosConFormatoInvalido_LanzaValidationSinTocarElRepositorio()
    {
        // Act
        var abrir = () => _servicio.AbrirAsync(new AbrirCuentaDto("", TipoCuenta.Ahorro, 10.555m));

        // Assert
        var error = await abrir.Should().ThrowAsync<ValidationException>();
        error.Which.Errors.Select(e => e.PropertyName).Should().BeEquivalentTo("Titular", "DepositoInicial");
        _repositorio.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task RetirarAsync_CuentaQueNoExiste_LanzaNoEncontrado()
    {
        // Arrange
        _repositorio.Setup(r => r.ObtenerAsync(99, It.IsAny<CancellationToken>())).ReturnsAsync((Cuenta?)null);

        // Act
        var retirar = () => _servicio.RetirarAsync(99, new OperacionDto(100m, null));

        // Assert
        await retirar.Should().ThrowAsync<NoEncontradoException>().WithMessage("No existe la cuenta con id 99.");
        _repositorio.Verify(r => r.GuardarCambiosAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task RetirarAsync_SaldoInsuficiente_LanzaReglaDeNegocioYNoGuarda()
    {
        // Arrange
        _repositorio.Setup(r => r.ObtenerAsync(3, It.IsAny<CancellationToken>())).ReturnsAsync(CuentaDeCarmen());

        // Act
        var retirar = () => _servicio.RetirarAsync(3, new OperacionDto(5_000m, null));

        // Assert
        await retirar.Should().ThrowAsync<ReglaDeNegocioException>().WithMessage("Saldo insuficiente*");
        _repositorio.Verify(r => r.GuardarCambiosAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task DepositarAsync_CuentaExiste_DevuelveElSaldoNuevoYGuarda()
    {
        // Arrange
        _repositorio.Setup(r => r.ObtenerAsync(3, It.IsAny<CancellationToken>())).ReturnsAsync(CuentaDeCarmen());

        // Act
        var cuenta = await _servicio.DepositarAsync(3, new OperacionDto(800m, "Depósito en ventanilla"));

        // Assert
        cuenta.Saldo.Should().Be(2_000m);
        _repositorio.Verify(r => r.GuardarCambiosAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ListarAsync_PaginaYTamanoFueraDeRango_LosAjustaAntesDeConsultar()
    {
        // Arrange
        _repositorio.Setup(r => r.ListarAsync(null, 1, 100, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Array.Empty<Cuenta>(), 0));

        // Act
        var pagina = await _servicio.ListarAsync(null, 0, 500);

        // Assert
        pagina.Should().BeEquivalentTo(new { Pagina = 1, TamanoPagina = 100, Total = 0 });
        _repositorio.Verify(r => r.ListarAsync(null, 1, 100, It.IsAny<CancellationToken>()), Times.Once);
    }
}

public sealed class RelojFijo(DateTimeOffset ahora) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => ahora;
}
