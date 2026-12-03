// PARA USAR ESTE ARCHIVO
// Qué hace: tests del validador: válidas con y sin guiones, null, vacía, letras, 10 y 12 dígitos, guiones mal
//           puestos, dígito verificador malo, cálculo del verificador, Normalizar y Formatear.
// Dónde va: tests/CedulaDominicana.Tests/
// Depende de: xUnit y el proyecto CedulaDominicana (ProjectReference en el .csproj).
// VA CONECTADO CON: src/CedulaDominicana/ValidadorCedula.cs. Los números son de ejemplo, no de personas reales.

namespace CedulaDominicana.Tests;

public class ValidadorCedulaTests
{
    [Theory]
    [InlineData("001-1234567-3")]          // el ejemplo del README (suma 27 -> 3)
    [InlineData("00112345673")]            // sin guiones
    [InlineData("  001-1234567-3  ")]      // espacios alrededor
    [InlineData("\t00112345673\n")]        // tabulador y salto de línea alrededor
    [InlineData("402-1234567-8")]
    [InlineData("031-9876543-4")]
    [InlineData("000-0000019-0")]          // verificador 0: la suma (10) ya es múltiplo de 10
    public void EsValida_CedulasCorrectas_DevuelveTrue(string cedula)
    {
        // Arrange: casos en InlineData

        // Act
        var resultado = ValidadorCedula.Validar(cedula);

        // Assert
        Assert.True(ValidadorCedula.EsValida(cedula));
        Assert.True(resultado.EsValida);
        Assert.Equal(MotivoRechazo.Ninguno, resultado.Motivo);
    }

    [Theory]
    [InlineData(null, MotivoRechazo.Vacia)]
    [InlineData("", MotivoRechazo.Vacia)]
    [InlineData("   ", MotivoRechazo.Vacia)]
    [InlineData("001-12A4567-3", MotivoRechazo.CaracteresNoValidos)]       // una letra
    [InlineData("ABCDEFGHIJK", MotivoRechazo.CaracteresNoValidos)]         // 11 letras
    [InlineData("001 1234567 3", MotivoRechazo.CaracteresNoValidos)]       // espacios en vez de guiones
    [InlineData("001.1234567.3", MotivoRechazo.CaracteresNoValidos)]
    [InlineData("００１１２３４５６７３", MotivoRechazo.CaracteresNoValidos)]  // dígitos de ancho completo
    [InlineData("0011234567", MotivoRechazo.LongitudIncorrecta)]           // 10 dígitos
    [InlineData("001123456734", MotivoRechazo.LongitudIncorrecta)]         // 12 dígitos
    [InlineData("001-123456-3", MotivoRechazo.LongitudIncorrecta)]         // 10 dígitos con guiones
    [InlineData("-", MotivoRechazo.LongitudIncorrecta)]
    [InlineData("0011-234567-3", MotivoRechazo.GuionesMalPuestos)]
    [InlineData("001-12345673", MotivoRechazo.GuionesMalPuestos)]          // falta un guion
    [InlineData("-00112345673", MotivoRechazo.GuionesMalPuestos)]
    [InlineData("001--1234567-3", MotivoRechazo.GuionesMalPuestos)]
    [InlineData("001-1234567-4", MotivoRechazo.DigitoVerificadorIncorrecto)]
    [InlineData("00112345670", MotivoRechazo.DigitoVerificadorIncorrecto)]
    [InlineData("101-1234567-3", MotivoRechazo.DigitoVerificadorIncorrecto)] // un dígito mal escrito
    [InlineData("001-2134567-3", MotivoRechazo.DigitoVerificadorIncorrecto)] // dos dígitos cambiados de lugar
    public void Validar_CedulasIncorrectas_DevuelveElMotivo(string? cedula, MotivoRechazo motivoEsperado)
    {
        // Arrange: casos en InlineData

        // Act
        var resultado = ValidadorCedula.Validar(cedula);

        // Assert
        Assert.False(resultado.EsValida);
        Assert.Equal(motivoEsperado, resultado.Motivo);
        Assert.False(ValidadorCedula.EsValida(cedula));
    }

    [Theory]
    [InlineData("0011234567", "La cédula debe tener 11 dígitos y tiene 10.")]
    [InlineData("001123456734", "La cédula debe tener 11 dígitos y tiene 12.")]
    [InlineData("", "La cédula es obligatoria.")]
    [InlineData("0011-234567-3", "Los guiones van así: 001-1234567-3.")]
    public void Validar_CedulaIncorrecta_ElMensajeExplicaElMotivo(string cedula, string mensajeEsperado)
    {
        // Arrange: casos en InlineData

        // Act
        var resultado = ValidadorCedula.Validar(cedula);

        // Assert
        Assert.Equal(mensajeEsperado, resultado.Mensaje);
    }

    [Theory]
    [InlineData("0011234567", 3)]   // 0+0+1+2+2+6+4+1+6+5 = 27 -> (10 - 7) % 10 = 3
    [InlineData("4021234567", 8)]
    [InlineData("0319876543", 4)]
    [InlineData("0000000019", 0)]   // suma 10 -> (10 - 0) % 10 = 0
    [InlineData("0000000000", 0)]
    public void CalcularDigitoVerificador_DiezDigitos_DevuelveElVerificador(string diezDigitos, int esperado)
    {
        // Arrange: casos en InlineData

        // Act
        var verificador = ValidadorCedula.CalcularDigitoVerificador(diezDigitos);

        // Assert
        Assert.Equal(esperado, verificador);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("123")]
    [InlineData("00112345673")]     // 11: ya trae el verificador
    [InlineData("00112345AB")]
    public void CalcularDigitoVerificador_EntradaQueNoSonDiezDigitos_LanzaArgumentException(string? entrada)
    {
        // Arrange: casos en InlineData

        // Act + Assert
        Assert.Throws<ArgumentException>(() => ValidadorCedula.CalcularDigitoVerificador(entrada!));
    }

    [Theory]
    [InlineData("001-1234567-3", "00112345673")]
    [InlineData(" 001 1234567 3 ", "00112345673")]
    [InlineData("00112345673", "00112345673")]
    [InlineData(null, "")]
    public void Normalizar_ConGuionesOEspacios_DevuelveSoloLosDigitos(string? cedula, string esperado)
    {
        // Arrange: casos en InlineData

        // Act
        var normalizada = ValidadorCedula.Normalizar(cedula);

        // Assert
        Assert.Equal(esperado, normalizada);
    }

    [Theory]
    [InlineData("00112345673", "001-1234567-3")]
    [InlineData("001-1234567-3", "001-1234567-3")]   // ya formateada: queda igual
    [InlineData(" 40212345678 ", "402-1234567-8")]
    public void Formatear_OnceDigitos_DevuelveElFormatoConGuiones(string cedula, string esperado)
    {
        // Arrange: casos en InlineData

        // Act
        var formateada = ValidadorCedula.Formatear(cedula);

        // Assert
        Assert.Equal(esperado, formateada);
        Assert.True(ValidadorCedula.EsValida(formateada));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("0011234567")]
    [InlineData("001-12A4567-3")]
    public void Formatear_SinOnceDigitos_LanzaArgumentException(string? cedula)
    {
        // Arrange: casos en InlineData

        // Act + Assert
        Assert.Throws<ArgumentException>(() => ValidadorCedula.Formatear(cedula));
    }
}
