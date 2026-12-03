// PARA USAR ESTE ARCHIVO
// Qué hace: prueba el "después" de D. Como TransferenciaService recibe interfaces, se prueba con mocks de Moq:
//           sin SQL Server ni servidor de correo. También comprueba que el registro en DI resuelve todo.
// Dónde va: tests/<TuProyecto>.Tests/
// Depende de: xunit, Moq, FluentAssertions, Microsoft.Extensions.DependencyInjection y el proyecto Solid (Solid.D.Despues).

using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Solid.D.Despues;

namespace Solid.Tests;

public class D_InversionDependenciasTests
{
    private readonly Mock<ICuentaRepository> _repositorio = new();
    private readonly Mock<INotificador> _notificador = new();
    private readonly Cuenta _origen = new() { Numero = "001-0001", CorreoTitular = "ana.perez@correo.com", Saldo = 10_000m };
    private readonly Cuenta _destino = new() { Numero = "001-0002", CorreoTitular = "luis.gomez@correo.com", Saldo = 2_500m };

    public D_InversionDependenciasTests()
    {
        // xUnit crea una instancia nueva de la clase por cada test: cada test arranca con mocks y saldos limpios.
        _repositorio.Setup(r => r.ObtenerPorNumero("001-0001")).Returns(_origen);
        _repositorio.Setup(r => r.ObtenerPorNumero("001-0002")).Returns(_destino);
    }

    private TransferenciaService CrearServicio() => new(_repositorio.Object, _notificador.Object);

    [Fact]
    public void Transferir_FondosSuficientes_ActualizaAmbasCuentasYNotificaAlTitular()
    {
        // Arrange
        var servicio = CrearServicio();

        // Act
        servicio.Transferir("001-0001", "001-0002", 1_000m);

        // Assert
        _origen.Saldo.Should().Be(9_000m);
        _destino.Saldo.Should().Be(3_500m);
        _repositorio.Verify(r => r.Actualizar(It.IsAny<Cuenta>()), Times.Exactly(2));
        _notificador.Verify(n => n.Enviar("ana.perez@correo.com", It.Is<string>(m => m.Contains("001-0002"))), Times.Once);
    }

    [Fact]
    public void Transferir_FondosInsuficientes_LanzaExcepcionYNoGuardaNiNotifica()
    {
        // Arrange
        var servicio = CrearServicio();

        // Act
        var accion = () => servicio.Transferir("001-0001", "001-0002", 50_000m);

        // Assert
        accion.Should().Throw<InvalidOperationException>().WithMessage("Fondos insuficientes*");
        _origen.Saldo.Should().Be(10_000m);
        _repositorio.Verify(r => r.Actualizar(It.IsAny<Cuenta>()), Times.Never);
        _notificador.Verify(n => n.Enviar(It.IsAny<string>(), It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public void AddTransferencias_RegistroEnDI_ResuelveTransferenciaServiceConSusDependencias()
    {
        // Arrange: ValidateOnBuild revisa al construir que cada dependencia esté registrada.
        var services = new ServiceCollection();
        services.AddTransferencias();
        using var provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
        using var scope = provider.CreateScope();

        // Act
        var servicio = scope.ServiceProvider.GetRequiredService<TransferenciaService>();

        // Assert
        servicio.Should().NotBeNull();
        scope.ServiceProvider.GetRequiredService<INotificador>().Should().BeOfType<SmtpNotificador>();
    }
}
