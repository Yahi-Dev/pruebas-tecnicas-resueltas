// PARA USAR ESTE ARCHIVO
// Qué hace: las mismas pruebas contra los dos repositorios ([InlineData("Ado")] y [InlineData("Dapper")]): si los dos
//           pasan lo mismo, se comportan igual. Incluye 20 transferencias en paralelo y dos errores típicos de ADO.NET
//           provocados a propósito.
// Dónde va: tests/CuentasSql.Tests/
// Depende de: BaseDeDatosFixture (base temporal en LocalDB).
// OJO: cada test crea sus propias cuentas (números desde 2000000001) para no depender del orden de los demás.

using CuentasSql.Api.Datos;
using Dapper;
using FluentAssertions;
using Microsoft.Data.SqlClient;

namespace CuentasSql.Tests;

[Collection("BaseDeDatos")]
public class RepositoriosTests(BaseDeDatosFixture bd)
{
    private static long _ultimoNumero = 2_000_000_000;

    private ICuentasRepositorio Repositorio(string tipo) => tipo switch
    {
        "Ado" => new CuentasRepositorioAdo(bd.Conexiones),
        "Dapper" => new CuentasRepositorioDapper(bd.Conexiones),
        _ => throw new ArgumentOutOfRangeException(nameof(tipo))
    };

    private static string NumeroNuevo() => Interlocked.Increment(ref _ultimoNumero).ToString();

    private static Task<int> CrearCuentaAsync(ICuentasRepositorio repositorio, decimal saldo, string titular = "Cliente de prueba") =>
        repositorio.CrearAsync(new CrearCuentaRequest(NumeroNuevo(), titular, TipoCuenta.Ahorro, saldo));

    private static Task Transferir(ICuentasRepositorio repositorio, bool conProcedimiento, int origen, int destino, decimal monto) =>
        conProcedimiento
            ? repositorio.TransferirConProcedimientoAsync(origen, destino, monto)
            : repositorio.TransferirAsync(origen, destino, monto);

    private async Task<int> ContarMovimientosAsync(int cuentaId)
    {
        await using var conexion = bd.Conexiones.Crear();
        return await conexion.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM dbo.Movimientos WHERE CuentaId = @cuentaId;", new { cuentaId });
    }

    [Theory]
    [InlineData("Ado")]
    [InlineData("Dapper")]
    public async Task Crear_DatosValidos_GuardaYDevuelveElId(string tipo)
    {
        var repositorio = Repositorio(tipo);
        var numero = NumeroNuevo();

        var id = await repositorio.CrearAsync(new CrearCuentaRequest(numero, "Rosa Castillo", TipoCuenta.Corriente, 1_500.50m));
        var cuenta = await repositorio.ObtenerAsync(id);

        cuenta.Should().NotBeNull();
        cuenta!.Id.Should().Be(id);
        cuenta.NumeroCuenta.Should().Be(numero);
        cuenta.Titular.Should().Be("Rosa Castillo");
        cuenta.Tipo.Should().Be(TipoCuenta.Corriente);
        cuenta.Saldo.Should().Be(1_500.50m);
        cuenta.Activa.Should().BeTrue();
        cuenta.FechaCreacion.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromMinutes(1));
    }

    [Theory]
    [InlineData("Ado")]
    [InlineData("Dapper")]
    public async Task Crear_NumeroRepetido_LanzaConflicto(string tipo)
    {
        var repositorio = Repositorio(tipo);

        var accion = () => repositorio.CrearAsync(new CrearCuentaRequest("1000000001", "Repetida", TipoCuenta.Ahorro, 0));

        await accion.Should().ThrowAsync<ConflictoException>().WithMessage("*1000000001*");
    }

    [Theory]
    [InlineData("Ado")]
    [InlineData("Dapper")]
    public async Task Buscar_PorTitular_FiltraYNoDejaInyectarSql(string tipo)
    {
        var repositorio = Repositorio(tipo);
        await CrearCuentaAsync(repositorio, 0, $"Titular Buscado {tipo}");

        var encontradas = await repositorio.BuscarAsync($"Buscado {tipo}", soloActivas: false);
        var inyeccion = await repositorio.BuscarAsync("' OR 1=1 --", soloActivas: false);

        encontradas.Should().ContainSingle().Which.Titular.Should().Be($"Titular Buscado {tipo}");
        inyeccion.Should().BeEmpty();   // el texto se busca tal cual, no se ejecuta
    }

    [Theory]
    [InlineData("Ado")]
    [InlineData("Dapper")]
    public async Task Buscar_SoloActivas_DejaFueraLasInactivas(string tipo)
    {
        var repositorio = Repositorio(tipo);

        var todas = await repositorio.BuscarAsync(null, soloActivas: false);
        var activas = await repositorio.BuscarAsync(null, soloActivas: true);

        todas.Should().Contain(c => c.NumeroCuenta == "1000000004" && !c.Activa);   // la inactiva de 03-datos.sql
        activas.Should().OnlyContain(c => c.Activa).And.HaveCount(todas.Count(c => c.Activa));
    }

    [Theory]
    [InlineData("Ado")]
    [InlineData("Dapper")]
    public async Task Actualizar_CuentaExistente_CambiaLosDatosSinTocarElSaldo(string tipo)
    {
        var repositorio = Repositorio(tipo);
        var id = await CrearCuentaAsync(repositorio, 100m);

        var actualizada = await repositorio.ActualizarAsync(id, new ActualizarCuentaRequest("Nombre Nuevo", TipoCuenta.Corriente, Activa: false));

        actualizada.Should().BeTrue();
        var cuenta = await repositorio.ObtenerAsync(id);
        cuenta!.Titular.Should().Be("Nombre Nuevo");
        cuenta.Tipo.Should().Be(TipoCuenta.Corriente);
        cuenta.Activa.Should().BeFalse();
        cuenta.Saldo.Should().Be(100m);
    }

    [Theory]
    [InlineData("Ado")]
    [InlineData("Dapper")]
    public async Task ObtenerActualizarEliminar_CuentaInexistente_DevuelvenNullOFalse(string tipo)
    {
        var repositorio = Repositorio(tipo);

        (await repositorio.ObtenerAsync(999_999)).Should().BeNull();
        (await repositorio.ActualizarAsync(999_999, new ActualizarCuentaRequest("X", TipoCuenta.Ahorro, true))).Should().BeFalse();
        (await repositorio.EliminarAsync(999_999)).Should().BeFalse();
    }

    [Theory]
    [InlineData("Ado")]
    [InlineData("Dapper")]
    public async Task Eliminar_SinMovimientos_LaBorra(string tipo)
    {
        var repositorio = Repositorio(tipo);
        var id = await CrearCuentaAsync(repositorio, 0);

        (await repositorio.EliminarAsync(id)).Should().BeTrue();
        (await repositorio.ObtenerAsync(id)).Should().BeNull();
    }

    [Theory]
    [InlineData("Ado")]
    [InlineData("Dapper")]
    public async Task Eliminar_ConMovimientos_LanzaConflictoYNoBorra(string tipo)
    {
        var repositorio = Repositorio(tipo);
        var origen = await CrearCuentaAsync(repositorio, 500m);
        var destino = await CrearCuentaAsync(repositorio, 0);
        await repositorio.TransferirAsync(origen, destino, 100m);

        var accion = () => repositorio.EliminarAsync(origen);

        await accion.Should().ThrowAsync<ConflictoException>();
        (await repositorio.ObtenerAsync(origen)).Should().NotBeNull();
    }

    [Theory]
    [InlineData("Ado", false)]
    [InlineData("Ado", true)]
    [InlineData("Dapper", false)]
    [InlineData("Dapper", true)]
    public async Task Transferir_SaldoSuficiente_MueveElDineroYRegistraLosMovimientos(string tipo, bool conProcedimiento)
    {
        var repositorio = Repositorio(tipo);
        var origen = await CrearCuentaAsync(repositorio, 1_000m);
        var destino = await CrearCuentaAsync(repositorio, 50m);

        await Transferir(repositorio, conProcedimiento, origen, destino, 300m);

        (await repositorio.ObtenerAsync(origen))!.Saldo.Should().Be(700m);
        (await repositorio.ObtenerAsync(destino))!.Saldo.Should().Be(350m);
        (await ContarMovimientosAsync(origen)).Should().Be(1);
        (await ContarMovimientosAsync(destino)).Should().Be(1);
    }

    [Theory]
    [InlineData("Ado", false)]
    [InlineData("Ado", true)]
    [InlineData("Dapper", false)]
    [InlineData("Dapper", true)]
    public async Task Transferir_SaldoInsuficiente_LanzaRechazoYNoCambiaNada(string tipo, bool conProcedimiento)
    {
        var repositorio = Repositorio(tipo);
        var origen = await CrearCuentaAsync(repositorio, 100m);
        var destino = await CrearCuentaAsync(repositorio, 0m);

        var accion = () => Transferir(repositorio, conProcedimiento, origen, destino, 100.01m);

        await accion.Should().ThrowAsync<OperacionRechazadaException>().WithMessage("Saldo insuficiente.");
        (await repositorio.ObtenerAsync(origen))!.Saldo.Should().Be(100m);
        (await repositorio.ObtenerAsync(destino))!.Saldo.Should().Be(0m);
        (await ContarMovimientosAsync(origen)).Should().Be(0);
    }

    [Theory]
    [InlineData("Ado", false)]
    [InlineData("Ado", true)]
    [InlineData("Dapper", false)]
    [InlineData("Dapper", true)]
    public async Task Transferir_CuentaInexistenteOInactiva_LanzaNoEncontrada(string tipo, bool conProcedimiento)
    {
        var repositorio = Repositorio(tipo);
        var origen = await CrearCuentaAsync(repositorio, 100m);

        await FluentActions.Awaiting(() => Transferir(repositorio, conProcedimiento, origen, 999_999, 10m))
            .Should().ThrowAsync<CuentaNoEncontradaException>();
        await FluentActions.Awaiting(() => Transferir(repositorio, conProcedimiento, 4, origen, 10m))   // la 4 está inactiva
            .Should().ThrowAsync<CuentaNoEncontradaException>();
        (await repositorio.ObtenerAsync(origen))!.Saldo.Should().Be(100m);
    }

    [Theory]
    [InlineData("Ado", false)]
    [InlineData("Ado", true)]
    [InlineData("Dapper", false)]
    [InlineData("Dapper", true)]
    public async Task Transferir_MontoCeroOMismaCuenta_LanzaRechazo(string tipo, bool conProcedimiento)
    {
        var repositorio = Repositorio(tipo);
        var origen = await CrearCuentaAsync(repositorio, 100m);
        var destino = await CrearCuentaAsync(repositorio, 0m);

        await FluentActions.Awaiting(() => Transferir(repositorio, conProcedimiento, origen, destino, 0m))
            .Should().ThrowAsync<OperacionRechazadaException>();
        await FluentActions.Awaiting(() => Transferir(repositorio, conProcedimiento, origen, origen, 10m))
            .Should().ThrowAsync<OperacionRechazadaException>();
    }

    [Theory]
    [InlineData("Ado", false)]
    [InlineData("Ado", true)]
    [InlineData("Dapper", false)]
    [InlineData("Dapper", true)]
    public async Task Transferir_VeinteALaVez_NoGastaMasDeLoQueHay(string tipo, bool conProcedimiento)
    {
        // 20 transferencias de 100 al mismo tiempo desde una cuenta con 1,000: pasan 10 y se rechazan 10.
        // Sin el UPDLOCK, varias leerían el mismo saldo y alguna terminaría en el CHECK (Saldo >= 0) con un error 547.
        var repositorio = Repositorio(tipo);
        var origen = await CrearCuentaAsync(repositorio, 1_000m);
        var destino = await CrearCuentaAsync(repositorio, 0m);

        var resultados = await Task.WhenAll(Enumerable.Range(0, 20).Select(async _ =>
        {
            try
            {
                await Transferir(Repositorio(tipo), conProcedimiento, origen, destino, 100m);
                return true;
            }
            catch (OperacionRechazadaException)
            {
                return false;
            }
        }));

        resultados.Count(hecha => hecha).Should().Be(10);
        (await repositorio.ObtenerAsync(origen))!.Saldo.Should().Be(0m);
        (await repositorio.ObtenerAsync(destino))!.Saldo.Should().Be(1_000m);
    }

    [Fact]
    public async Task Ado_ComandoSinLaTransaccion_ConUnaTransaccionAbierta_Falla()
    {
        await using var conexion = bd.Conexiones.Crear();
        await conexion.OpenAsync();
        await using var transaccion = await conexion.BeginTransactionAsync();
        await using var comando = new SqlCommand("SELECT COUNT(*) FROM dbo.Cuentas;", conexion);   // falta la transacción

        var accion = () => comando.ExecuteScalarAsync();

        await accion.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*requires the command to have a transaction when the connection assigned to the command is in a pending local transaction*");
    }

    [Fact]
    public async Task Ado_ParametroConNullDeCSharp_Falla()
    {
        await using var conexion = bd.Conexiones.Crear();
        await using var comando = new SqlCommand("SELECT COUNT(*) FROM dbo.Cuentas WHERE (@Titular IS NULL OR Titular = @Titular);", conexion);
        comando.Parameters.AddWithValue("@Titular", null!);   // el error: va DBNull.Value
        await conexion.OpenAsync();

        var accion = () => comando.ExecuteScalarAsync();

        await accion.Should().ThrowAsync<SqlException>().WithMessage("*expects the parameter '@Titular', which was not supplied*");
    }
}
