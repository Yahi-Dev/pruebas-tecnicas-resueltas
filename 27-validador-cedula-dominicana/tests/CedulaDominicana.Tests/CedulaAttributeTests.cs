// PARA USAR ESTE ARCHIVO
// Qué hace: tests del atributo [Cedula] con Validator.TryValidateObject, que es lo mismo que corre ASP.NET Core
//           al validar el DTO antes de entrar al controller ([ApiController] responde 400 con estos mensajes).
// Dónde va: tests/CedulaDominicana.Tests/
// Depende de: CedulaAttribute y System.ComponentModel.DataAnnotations.

using System.ComponentModel.DataAnnotations;

namespace CedulaDominicana.Tests;

public class CedulaAttributeTests
{
    // Un DTO como el de una API: cédula obligatoria, garante opcional y un mensaje propio.
    private sealed class SolicitudPrestamoDto
    {
        [Required(ErrorMessage = "La cédula es obligatoria.")]
        [Cedula]
        public string? Cedula { get; set; }

        [Cedula]
        public string? CedulaGarante { get; set; }

        [Cedula(ErrorMessage = "La cédula del cónyuge no es válida.")]
        public string? CedulaConyuge { get; set; }
    }

    private sealed class ModeloConCedulaNumerica
    {
        [Cedula]
        public long Cedula { get; set; } = 112345673;   // 001-1234567-3 perdió los ceros
    }

    private static List<ValidationResult> ValidarModelo(object modelo)
    {
        var errores = new List<ValidationResult>();
        Validator.TryValidateObject(modelo, new ValidationContext(modelo), errores, validateAllProperties: true);
        return errores;
    }

    [Theory]
    [InlineData("001-1234567-3")]
    [InlineData("00112345673")]
    public void Cedula_Valida_NoDaErrores(string cedula)
    {
        // Arrange
        var dto = new SolicitudPrestamoDto { Cedula = cedula };

        // Act
        var errores = ValidarModelo(dto);

        // Assert
        Assert.Empty(errores);
    }

    [Theory]
    [InlineData("001-1234567-4", "El dígito verificador no corresponde; revisa que la cédula esté bien escrita.")]
    [InlineData("0011234567", "La cédula debe tener 11 dígitos y tiene 10.")]
    [InlineData("001-12A4567-3", "La cédula solo puede tener números y guiones.")]
    public void Cedula_Invalida_DaUnErrorConElMotivoEnElCampo(string cedula, string mensajeEsperado)
    {
        // Arrange
        var dto = new SolicitudPrestamoDto { Cedula = cedula };

        // Act
        var errores = ValidarModelo(dto);

        // Assert
        var error = Assert.Single(errores);
        Assert.Equal(mensajeEsperado, error.ErrorMessage);
        Assert.Equal(["Cedula"], error.MemberNames);
    }

    [Fact]
    public void Cedula_Null_SoloDaElErrorDeRequired()
    {
        // Arrange
        var dto = new SolicitudPrestamoDto { Cedula = null };

        // Act
        var errores = ValidarModelo(dto);

        // Assert
        var error = Assert.Single(errores);
        Assert.Equal("La cédula es obligatoria.", error.ErrorMessage);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void CedulaOpcional_NullOVacia_NoDaErrores(string? cedulaGarante)
    {
        // Arrange: sin [Required], [Cedula] deja pasar el campo vacío.
        var dto = new SolicitudPrestamoDto { Cedula = "001-1234567-3", CedulaGarante = cedulaGarante };

        // Act
        var errores = ValidarModelo(dto);

        // Assert
        Assert.Empty(errores);
    }

    [Fact]
    public void Cedula_ConErrorMessagePropio_UsaEseMensaje()
    {
        // Arrange
        var dto = new SolicitudPrestamoDto { Cedula = "001-1234567-3", CedulaConyuge = "123" };

        // Act
        var errores = ValidarModelo(dto);

        // Assert
        var error = Assert.Single(errores);
        Assert.Equal("La cédula del cónyuge no es válida.", error.ErrorMessage);
        Assert.Equal(["CedulaConyuge"], error.MemberNames);
    }

    [Fact]
    public void Cedula_EnUnaPropiedadNumerica_DaError()
    {
        // Arrange
        var modelo = new ModeloConCedulaNumerica();

        // Act
        var errores = ValidarModelo(modelo);

        // Assert
        Assert.Equal("La cédula debe ser texto, no un número.", Assert.Single(errores).ErrorMessage);
    }
}
