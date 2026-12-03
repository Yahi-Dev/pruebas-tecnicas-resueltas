// PARA USAR ESTE ARCHIVO
// Qué hace: tests unitarios de las validaciones (sin levantar la app): MayorDeEdad, formato de cédula del ViewModel
//           y la normalización de la cédula.
// Dónde va: tests/ClientesMvc.Tests/

using System.ComponentModel.DataAnnotations;
using ClientesMvc.Models;
using ClientesMvc.Validaciones;
using FluentAssertions;

namespace ClientesMvc.Tests;

public class ValidacionesTests
{
    [Fact]
    public void MayorDeEdad_CumpleDieciochoHoy_EsValido()
    {
        // Arrange
        var regla = new MayorDeEdadAttribute(18);

        // Act
        var valido = regla.IsValid(DateTime.Today.AddYears(-18));

        // Assert
        valido.Should().BeTrue();
    }

    [Fact]
    public void MayorDeEdad_LeFaltaUnDiaParaLosDieciocho_NoEsValidoYDiceLaEdad()
    {
        // Arrange
        var regla = new MayorDeEdadAttribute(18);

        // Act
        var valido = regla.IsValid(DateTime.Today.AddYears(-18).AddDays(1));

        // Assert
        valido.Should().BeFalse();
        regla.FormatErrorMessage("Fecha de nacimiento").Should().Be("El cliente debe tener al menos 18 años.");
    }

    [Fact]
    public void MayorDeEdad_FechaVacia_EsValidoPorqueEsoLoRevisaRequired()
    {
        // Act
        var valido = new MayorDeEdadAttribute().IsValid(null);

        // Assert
        valido.Should().BeTrue();
    }

    [Theory]
    [InlineData("00112345678", true)]
    [InlineData("001-1234567-8", true)]
    [InlineData("001-123456-78", false)]
    [InlineData("0011234567", false)]
    [InlineData("001-1234567-X", false)]
    public void Cedula_FormatoDelViewModel_ValidaOnceDigitosConOSinGuiones(string cedula, bool esperado)
    {
        // Arrange: valida solo la propiedad Cedula con las mismas DataAnnotations que usa MVC.
        var vm = new ClienteFormViewModel { Cedula = cedula };
        var contexto = new ValidationContext(vm) { MemberName = nameof(ClienteFormViewModel.Cedula) };

        // Act
        var valido = Validator.TryValidateProperty(vm.Cedula, contexto, new List<ValidationResult>());

        // Assert
        valido.Should().Be(esperado);
    }

    [Fact]
    public void Cedulas_NormalizarYFormatear_GuardaSinGuionesYMuestraConGuiones()
    {
        // Act
        var normalizada = Cedulas.Normalizar("001-1234567-8");
        var formateada = Cedulas.Formatear(normalizada);

        // Assert
        normalizada.Should().Be("00112345678");
        formateada.Should().Be("001-1234567-8");
    }
}
