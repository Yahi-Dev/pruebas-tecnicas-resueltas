// PARA USAR ESTE ARCHIVO
// Qué hace: un test por ejercicio con el resultado esperado, más los errores típicos de LINQ provocados a propósito
//           (lista vacía, clave repetida, colección modificada) y la ejecución diferida.
// Dónde va: tests/LinqEjercicios.Tests/
// Depende de: el proyecto src/LinqEjercicios (ProjectReference) y FluentAssertions.
// VA CONECTADO CON: 10-sql-consultas. Los datos son los mismos, así que cada valor esperado se puede comparar con
//                   el resultado de su consulta SQL.

using FluentAssertions;
using LinqEjercicios.Datos;

namespace LinqEjercicios.Tests;

public class EjerciciosTests
{
    private static readonly IReadOnlyList<Cliente> Clientes = DatosDePrueba.Clientes;
    private static readonly IReadOnlyList<Cuenta> Cuentas = DatosDePrueba.Cuentas;
    private static readonly IReadOnlyList<Transaccion> Transacciones = DatosDePrueba.Transacciones;

    [Fact]
    public void DatosDePrueba_MismosQueElProyecto10_TienenLasMismasCantidades()
    {
        Clientes.Should().HaveCount(12);
        Cuentas.Should().HaveCount(15);
        Transacciones.Select(t => t.Id).Should().Equal(Enumerable.Range(1, 46));
    }

    [Fact]
    public void DatosDePrueba_SaldoDeCadaCuenta_CuadraConSusMovimientos()
    {
        foreach (var cuenta in Cuentas)
            Transacciones.Where(t => t.CuentaId == cuenta.Id).Sum(t => t.MontoConSigno)
                .Should().Be(cuenta.Saldo, $"la cuenta {cuenta.Numero} debe cuadrar con sus movimientos");
    }

    [Fact]
    public void CuentasConSaldoMayorA_50Mil_DevuelveTresCuentas()
    {
        Ejercicios.CuentasConSaldoMayorA(Cuentas, 50_000m).Select(c => c.Numero)
            .Should().Equal("1000000002", "1000000005", "1000000011");
    }

    [Fact]
    public void Contactos_ClienteSinEmail_MuestraTextoEnSuLugar()
    {
        var contactos = Ejercicios.Contactos(Clientes);

        contactos.Should().HaveCount(12);
        contactos.Should().ContainSingle(c => c.Email == "(sin email)").Which.Nombre.Should().Be("Pedro Almonte");
    }

    [Fact]
    public void ClientesPorProvinciaYNombre_OrdenaPorProvinciaYDentroPorNombre()
    {
        var ordenados = Ejercicios.ClientesPorProvinciaYNombre(Clientes);

        ordenados.Select(c => c.Provincia).Distinct()
            .Should().Equal("Distrito Nacional", "La Altagracia", "La Romana", "Santiago");
        ordenados.Where(c => c.Provincia == "Santiago").Select(c => c.Nombre)
            .Should().Equal("Juan Pérez", "Luis Rodríguez", "María Gómez");
    }

    [Theory]
    [InlineData("00100000007", "Rosa Castillo")]
    [InlineData("99999999999", null)]
    public void BuscarPorCedula_DevuelveElClienteONull(string cedula, string? nombreEsperado)
    {
        (Ejercicios.BuscarPorCedula(Clientes, cedula)?.Nombre).Should().Be(nombreEsperado);
    }

    [Fact]
    public void First_SinCoincidencias_LanzaExcepcion()
    {
        var accion = () => Clientes.First(c => c.Cedula == "99999999999");

        accion.Should().Throw<InvalidOperationException>().WithMessage("Sequence contains no matching element");
    }

    [Fact]
    public void Single_ConDosCoincidencias_LanzaExcepcion()
    {
        // Los clientes 1 y 11 comparten email.
        var accion = () => Clientes.Single(c => c.Email == "ana.martinez@correo.com");

        accion.Should().Throw<InvalidOperationException>().WithMessage("Sequence contains more than one matching element");
    }

    [Fact]
    public void Verificaciones_AnyYAll_DevuelvenTrue()
    {
        var (algunoSinEmail, todasConSaldoNoNegativo) = Ejercicios.Verificaciones(Clientes, Cuentas);

        algunoSinEmail.Should().BeTrue();
        todasConSaldoNoNegativo.Should().BeTrue();
    }

    [Fact]
    public void All_ListaVacia_DevuelveTrue()
    {
        new List<Cuenta>().All(c => c.Saldo > 1_000_000m).Should().BeTrue();
    }

    [Fact]
    public void ContarAhorroActivas_DevuelveNueve()
    {
        Ejercicios.ContarAhorroActivas(Cuentas).Should().Be(9);
    }

    [Fact]
    public void EstadisticasEnPesos_CalculaTotalPromedioMaximoYMinimo()
    {
        Ejercicios.EstadisticasEnPesos(Cuentas)
            .Should().Be(new EstadisticasSaldo(587_500m, 45_192.31m, 190_000m, 0m, "1000000011"));
    }

    [Fact]
    public void EstadisticasEnPesos_ListaVacia_AverageLanzaExcepcion()
    {
        var accion = () => Ejercicios.EstadisticasEnPesos([]);

        accion.Should().Throw<InvalidOperationException>().WithMessage("Sequence contains no elements");
    }

    [Fact]
    public void ResumenPorTipo_AgrupaCuentasEnPesos()
    {
        Ejercicios.ResumenPorTipo(Cuentas).Should().Equal(
            new ResumenPorTipo(TipoCuenta.Ahorro, 10, 155_000m),
            new ResumenPorTipo(TipoCuenta.Corriente, 3, 432_500m));
    }

    [Fact]
    public void ClientesConMasDeUnaCuenta_DevuelveTresClientes()
    {
        Ejercicios.ClientesConMasDeUnaCuenta(Clientes, Cuentas).Should().Equal(
            new NombreYCantidad("Ana Martínez", 3),
            new NombreYCantidad("Carmen Peña", 2),
            new NombreYCantidad("María Gómez", 2));
    }

    [Fact]
    public void TransaccionesConCliente_UneTransaccionCuentaYCliente()
    {
        var filas = Ejercicios.TransaccionesConCliente(Transacciones, Cuentas, Clientes);

        filas.Should().HaveCount(46);
        filas.Single(f => f.TransaccionId == 11)
            .Should().Be(new TransaccionConCliente(11, "Rosa Castillo", "1000000011", TipoTransaccion.Deposito, 250_000m));
    }

    [Fact]
    public void CuentasPorCliente_GroupJoin_IncluyeAlClienteSinCuentas()
    {
        var filas = Ejercicios.CuentasPorCliente(Clientes, Cuentas);

        filas.Should().HaveCount(12);
        filas[^1].Should().Be(new NombreYCantidad("Rafael Díaz", 0));
        filas.Sum(f => f.Cantidad).Should().Be(15);
    }

    [Fact]
    public void Join_ClienteSinCuentas_QuedaFuera()
    {
        // La diferencia con el GroupJoin de arriba: un Join (INNER JOIN) no devuelve a Rafael Díaz.
        var nombres = Clientes.Join(Cuentas, cl => cl.Id, cu => cu.ClienteId, (cl, cu) => cl.Nombre).Distinct();

        nombres.Should().HaveCount(11).And.NotContain("Rafael Díaz");
    }

    [Theory]
    [InlineData("Santiago", new[] { "1000000004", "1000000008", "1000000009", "1000000012" })]
    [InlineData("La Romana", new[] { "1000000007", "1000000013" })]
    [InlineData("Samaná", new string[0])]
    public void CuentasDeProvincia_SelectMany_AplanaLasCuentas(string provincia, string[] esperadas)
    {
        Ejercicios.CuentasDeProvincia(Clientes, Cuentas, provincia).Should().Equal(esperadas);
    }

    [Fact]
    public void ProvinciasDistintas_DevuelveCuatroOrdenadas()
    {
        Ejercicios.ProvinciasDistintas(Clientes).Should().Equal("Distrito Nacional", "La Altagracia", "La Romana", "Santiago");
    }

    [Fact]
    public void DistinctBy_EmailRepetido_SeQuedaConElPrimero()
    {
        var unoPorEmail = Clientes.Where(c => c.Email is not null).DistinctBy(c => c.Email).ToList();

        unoPorEmail.Should().HaveCount(10);
        unoPorEmail.Should().Contain(c => c.Id == 1).And.NotContain(c => c.Id == 11);
    }

    [Theory]
    [InlineData(1, new[] { 46, 45, 44, 43, 42 })]
    [InlineData(2, new[] { 41, 40, 39, 38, 37 })]
    [InlineData(10, new[] { 1 })]
    [InlineData(11, new int[0])]
    public void Paginar_DevuelveLaPaginaPedida(int pagina, int[] idsEsperados)
    {
        Ejercicios.Paginar(Transacciones, pagina, tamanoPagina: 5).Select(t => t.Id).Should().Equal(idsEsperados);
    }

    [Fact]
    public void Top3ClientesPorSaldo_DevuelveLosTresMayores()
    {
        Ejercicios.Top3ClientesPorSaldo(Clientes, Cuentas).Should().Equal(
            new NombreYMonto("Rosa Castillo", 190_000m),
            new NombreYMonto("Carmen Peña", 183_000m),
            new NombreYMonto("Ana Martínez", 101_500m));
    }

    [Fact]
    public void DepositadoPorMes_AgrupaPorAnioYMes()
    {
        Ejercicios.DepositadoPorMes(Transacciones).Should().Equal(
            new TotalMensual(new DateOnly(2026, 1, 1), 14, 542_000m),
            new TotalMensual(new DateOnly(2026, 2, 1), 6, 135_000m),
            new TotalMensual(new DateOnly(2026, 3, 1), 4, 86_500m));
    }

    [Fact]
    public void SaldoAcumulado_Cuenta1_TerminaEnElSaldoDeLaCuenta()
    {
        var saldos = Ejercicios.SaldoAcumulado(Transacciones, cuentaId: 1);

        saldos.Select(s => s.Saldo).Should().Equal(50_000m, 45_000m, 35_000m, 47_000m, 39_000m, 34_000m);
        saldos[^1].Saldo.Should().Be(Cuentas.Single(c => c.Id == 1).Saldo);
    }

    [Fact]
    public void EjecucionDiferida_LaConsultaCorreCuandoSeRecorre()
    {
        var numeros = new List<int> { 1, 2, 3 };
        var mayoresA1 = numeros.Where(n => n > 1);          // todavía no se ejecutó
        var copia = numeros.Where(n => n > 1).ToList();      // ToList la ejecuta ahora

        numeros.Add(4);

        mayoresA1.Should().Equal(2, 3, 4);                   // ve el 4 porque se ejecuta aquí
        copia.Should().Equal(2, 3);
    }

    [Fact]
    public void Foreach_ModificarLaListaMientrasSeRecorre_LanzaExcepcion()
    {
        var numeros = new List<int> { 1, 2, 3 };

        var accion = () =>
        {
            foreach (var numero in numeros.Where(x => x > 1))
                numeros.Remove(numero);
        };

        accion.Should().Throw<InvalidOperationException>().WithMessage("Collection was modified*");
    }

    [Fact]
    public void TransaccionesDuplicadas_EncuentraLas17Y18()
    {
        Ejercicios.TransaccionesDuplicadas(Transacciones).Should().ContainSingle().Which.Should().Equal(17, 18);
    }

    [Fact]
    public void ClientesSinMovimientosEn_Marzo_DevuelveTresClientes()
    {
        Ejercicios.ClientesSinMovimientosEn(Cuentas, Transacciones, 2026, 3).Should().Equal(6, 9, 11);
    }

    [Fact]
    public void SaldoPorNumeroYCuentasPorClienteId_BuscanPorClave()
    {
        Ejercicios.SaldoPorNumero(Cuentas)["1000000005"].Should().Be(175_000m);

        var cuentasPorCliente = Ejercicios.CuentasPorClienteId(Cuentas);
        cuentasPorCliente[1].Should().HaveCount(3);
        cuentasPorCliente[10].Should().BeEmpty();            // en un Dictionary sería KeyNotFoundException
    }

    [Fact]
    public void ToDictionary_ClaveRepetida_LanzaExcepcion()
    {
        var accion = () => Clientes.Where(c => c.Email is not null).ToDictionary(c => c.Email!);

        accion.Should().Throw<ArgumentException>().WithMessage("An item with the same key has already been added*");
    }
}
