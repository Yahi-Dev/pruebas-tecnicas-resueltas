// PARA USAR ESTE ARCHIVO
// Qué hace: pruebas de los endpoints con WebApplicationFactory contra la base temporal: códigos 200, 201, 400, 404,
//           409 y 422 con ProblemDetails, y el cambio de implementación con "AccesoDatos".
// Dónde va: tests/CuentasSql.Tests/
// Depende de: BaseDeDatosFixture y "public partial class Program { }" al final de Program.cs.

using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using CuentasSql.Api.Datos;
using FluentAssertions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;

namespace CuentasSql.Tests;

[Collection("BaseDeDatos")]
public class ApiTests(BaseDeDatosFixture bd)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    // La API apuntando a la base temporal y con la implementación pedida.
    private sealed class Api(string cadenaConexion, string accesoDatos) : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Testing");
            builder.UseSetting("ConnectionStrings:Banco", cadenaConexion);
            builder.UseSetting("AccesoDatos", accesoDatos);
        }
    }

    [Theory]
    [InlineData("Ado")]
    [InlineData("Dapper")]
    public async Task GetCuentas_ConCualquierImplementacion_Devuelve200ConLosDatos(string accesoDatos)
    {
        await using var api = new Api(bd.CadenaConexion, accesoDatos);

        var cuentas = await api.CreateClient().GetFromJsonAsync<List<Cuenta>>("api/cuentas", Json);

        cuentas.Should().Contain(c => c.NumeroCuenta == "1000000001" && c.Titular == "Ana Martínez" && c.Tipo == TipoCuenta.Ahorro);
    }

    [Fact]
    public async Task GetCuenta_Inexistente_Devuelve404()
    {
        await using var api = new Api(bd.CadenaConexion, "Dapper");

        var respuesta = await api.CreateClient().GetAsync("api/cuentas/999999");

        respuesta.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task PostCuenta_Valida_Devuelve201ConLocation()
    {
        await using var api = new Api(bd.CadenaConexion, "Dapper");

        var respuesta = await api.CreateClient().PostAsJsonAsync("api/cuentas",
            new { numeroCuenta = "3000000001", titular = "Cuenta Nueva", tipo = "Corriente", saldoInicial = 10 });

        respuesta.StatusCode.Should().Be(HttpStatusCode.Created);
        respuesta.Headers.Location!.AbsolutePath.Should().MatchRegex("^/api/cuentas/[0-9]+$");
        var creada = await respuesta.Content.ReadFromJsonAsync<Cuenta>(Json);
        creada!.Tipo.Should().Be(TipoCuenta.Corriente);
        creada.Saldo.Should().Be(10m);
    }

    [Fact]
    public async Task PostCuenta_NumeroRepetido_Devuelve409()
    {
        await using var api = new Api(bd.CadenaConexion, "Ado");

        var respuesta = await api.CreateClient().PostAsJsonAsync("api/cuentas",
            new { numeroCuenta = "1000000001", titular = "Repetida", tipo = "Ahorro", saldoInicial = 0 });

        respuesta.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await respuesta.Content.ReadFromJsonAsync<ProblemDetails>())!.Detail.Should().Contain("1000000001");
    }

    [Fact]
    public async Task PostCuenta_DatosInvalidos_Devuelve400ConErroresPorCampo()
    {
        await using var api = new Api(bd.CadenaConexion, "Dapper");

        var respuesta = await api.CreateClient().PostAsJsonAsync("api/cuentas",
            new { numeroCuenta = "12AB", titular = "", tipo = "Ahorro", saldoInicial = -5 });

        respuesta.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var problema = await respuesta.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        problema!.Errors.Keys.Should().Contain(new[] { "NumeroCuenta", "Titular", "SaldoInicial" });
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task PostTransferencia_SaldoInsuficiente_Devuelve422ConElMensaje(bool usarProcedimiento)
    {
        await using var api = new Api(bd.CadenaConexion, "Dapper");

        // La cuenta 3 de 03-datos.sql tiene saldo 0.
        var respuesta = await api.CreateClient().PostAsJsonAsync("api/transferencias",
            new { origenId = 3, destinoId = 1, monto = 100, usarProcedimiento });

        respuesta.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        (await respuesta.Content.ReadFromJsonAsync<ProblemDetails>())!.Detail.Should().Be("Saldo insuficiente.");
    }

    [Fact]
    public async Task PostTransferencia_Valida_Devuelve200ConLosSaldosNuevos()
    {
        await using var api = new Api(bd.CadenaConexion, "Ado");
        var cliente = api.CreateClient();
        var origen = await CrearAsync(cliente, "3000000010", 1_000);
        var destino = await CrearAsync(cliente, "3000000011", 0);

        var respuesta = await cliente.PostAsJsonAsync("api/transferencias",
            new { origenId = origen.Id, destinoId = destino.Id, monto = 250.75m, usarProcedimiento = true });

        respuesta.StatusCode.Should().Be(HttpStatusCode.OK);
        var resultado = await respuesta.Content.ReadFromJsonAsync<TransferenciaResponse>(Json);
        resultado!.Origen.Saldo.Should().Be(749.25m);
        resultado.Destino.Saldo.Should().Be(250.75m);
    }

    private static async Task<Cuenta> CrearAsync(HttpClient cliente, string numero, decimal saldo)
    {
        var respuesta = await cliente.PostAsJsonAsync("api/cuentas",
            new { numeroCuenta = numero, titular = "Cliente de prueba", tipo = "Ahorro", saldoInicial = saldo });
        respuesta.EnsureSuccessStatusCode();
        return (await respuesta.Content.ReadFromJsonAsync<Cuenta>(Json))!;
    }
}
