// PARA USAR ESTE ARCHIVO
// Qué hace: tests de los validadores con el TestHelper de FluentValidation (viene en el mismo paquete):
//           TestValidate + ShouldHaveValidationErrorFor dicen qué campo falló sin levantar la API.
// Dónde va: tests/Cuentas.Tests/

using Cuentas.Api.Cuentas;
using Cuentas.Api.Datos;
using FluentAssertions;
using FluentValidation.TestHelper;

namespace Cuentas.Tests;

public class ValidadoresTests
{
    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void AbrirCuenta_TitularVacio_FallaElTitular(string titular)
    {
        var resultado = new AbrirCuentaValidator().TestValidate(new AbrirCuentaCommand(titular, TipoCuenta.Ahorro, 0m));

        resultado.ShouldHaveValidationErrorFor(x => x.Titular);
    }

    [Fact]
    public void AbrirCuenta_AhorroSinDeposito_EsValida()
    {
        var resultado = new AbrirCuentaValidator().TestValidate(new AbrirCuentaCommand("Rosa Castillo", TipoCuenta.Ahorro, 0m));

        resultado.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void AbrirCuenta_CorrienteConMenosDelMinimo_FallaConElMensajePropio()
    {
        var resultado = new AbrirCuentaValidator().TestValidate(new AbrirCuentaCommand("Rosa Castillo", TipoCuenta.Corriente, 999.99m));

        resultado.ShouldHaveValidationErrorFor(x => x.DepositoInicial)
            .WithErrorMessage("La cuenta corriente se abre con al menos 1,000.00.");
    }

    [Fact]
    public void AbrirCuenta_TipoQueNoExiste_FallaElTipo()
    {
        var resultado = new AbrirCuentaValidator().TestValidate(new AbrirCuentaCommand("Rosa Castillo", (TipoCuenta)5, 0m));

        resultado.ShouldHaveValidationErrorFor(x => x.Tipo);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-50)]
    public void Depositar_MontoCeroONegativo_FallaElMonto(decimal monto)
    {
        var resultado = new DepositarValidator().TestValidate(new DepositarCommand(1, monto, null));

        resultado.ShouldHaveValidationErrorFor(x => x.Monto);
    }

    [Fact]
    public void Retirar_MontoConTresDecimales_FallaElMonto()
    {
        var resultado = new RetirarValidator().TestValidate(new RetirarCommand(1, 10.555m, null));

        resultado.ShouldHaveValidationErrorFor(x => x.Monto);
    }

    [Fact]
    public void Retirar_MontoConCerosAlFinal_EsValido()
    {
        // 10.500 tiene tres decimales escritos, pero ignoreTrailingZeros lo cuenta como 10.50.
        var resultado = new RetirarValidator().TestValidate(new RetirarCommand(1, 10.500m, null));

        resultado.ShouldNotHaveAnyValidationErrors();
    }

    [Theory]
    [InlineData(0, 20)]
    [InlineData(1, 0)]
    [InlineData(1, 101)]
    public void ListarCuentas_PaginaOTamanoFueraDeRango_Falla(int pagina, int tamano)
    {
        var resultado = new ListarCuentasValidator().TestValidate(new ListarCuentasQuery { Pagina = pagina, TamanoPagina = tamano });

        resultado.IsValid.Should().BeFalse();
    }
}
