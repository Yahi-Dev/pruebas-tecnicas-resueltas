// PARA USAR ESTE ARCHIVO
// Qué hace: prueba el "después" de S. Cada pieza se prueba sola (sin correo ni BD) y el orquestador con mocks.
// Dónde va: tests/<TuProyecto>.Tests/
// Depende de: xunit, Moq, FluentAssertions y el proyecto Solid (Solid.S.Despues).

using FluentAssertions;
using Moq;
using Solid.S.Despues;

namespace Solid.Tests;

public class S_ResponsabilidadUnicaTests
{
    private static readonly IReadOnlyList<Movimiento> Movimientos = new List<Movimiento>
    {
        new(new DateTime(2026, 11, 5, 0, 0, 0, DateTimeKind.Utc), "Depósito nómina", 1_500m),
        new(new DateTime(2026, 11, 10, 0, 0, 0, DateTimeKind.Utc), "Pago tarjeta", -800m),
    };

    [Fact]
    public void Calcular_CreditosYDebitos_DevuelveTotalesYSaldoFinal()
    {
        // Arrange: el cálculo se prueba solo; antes había que tener SMTP y SQL Server para llegar aquí.
        var calculador = new CalculadorEstadoCuenta();

        // Act
        var estado = calculador.Calcular("001-0001", 1_000m, Movimientos);

        // Assert
        estado.TotalCreditos.Should().Be(1_500m);
        estado.TotalDebitos.Should().Be(800m);
        estado.SaldoFinal.Should().Be(1_700m);
    }

    [Fact]
    public void Formatear_EstadoCuenta_IncluyeNumeroDeCuentaYSaldoFinal()
    {
        // Arrange
        var estado = new CalculadorEstadoCuenta().Calcular("001-0001", 1_000m, Movimientos);
        var formateador = new FormateadorEstadoCuentaTexto();

        // Act
        var texto = formateador.Formatear(estado);

        // Assert
        texto.Should().Contain("ESTADO DE CUENTA 001-0001")
            .And.Contain("Saldo final: RD$ 1,700.00");
    }

    [Fact]
    public void Generar_DatosValidos_GuardaUnaVezYEnviaAlCorreoDelCliente()
    {
        // Arrange: correo y base de datos simulados con Moq.
        var formateador = new Mock<IFormateadorEstadoCuenta>();
        formateador.Setup(f => f.Formatear(It.IsAny<EstadoCuenta>())).Returns("contenido del estado");
        var notificador = new Mock<INotificadorEstadoCuenta>();
        var repositorio = new Mock<IEstadoCuentaRepository>();
        var servicio = new EstadoCuentaService(
            new CalculadorEstadoCuenta(), formateador.Object, notificador.Object, repositorio.Object);

        // Act
        var estado = servicio.Generar("001-0001", "ana.perez@correo.com", 1_000m, Movimientos);

        // Assert
        estado.SaldoFinal.Should().Be(1_700m);
        repositorio.Verify(r => r.Guardar(It.Is<EstadoCuenta>(e => e.SaldoFinal == 1_700m)), Times.Once);
        notificador.Verify(n => n.Enviar("ana.perez@correo.com", "contenido del estado"), Times.Once);
    }
}
