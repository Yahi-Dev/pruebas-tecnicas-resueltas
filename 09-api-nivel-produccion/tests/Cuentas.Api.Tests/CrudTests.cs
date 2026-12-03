// PARA USAR ESTE ARCHIVO
// Qué hace: tests de POST, PUT y DELETE: 201 con Location, 409 por número repetido, 400 de validación,
//           204 y 404, y que el PUT borra la cuenta de la caché.
// Dónde va: proyecto de tests.
// Depende de: ApiFactory. Cada test usa su propia cuenta para no depender del orden en que corren.

using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Cuentas.Api.Application.Cuentas;
using Cuentas.Api.Infrastructure;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Cuentas.Api.Tests;

public class CrudTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private readonly HttpClient _cliente = factory.CreateClient();

    private Task<HttpResponseMessage> CrearAsync(string numero, string titular = "Cliente de Prueba", string tipo = "Ahorro", decimal saldo = 100m) =>
        _cliente.PostAsJsonAsync("api/v1/cuentas", new { numeroCuenta = numero, titular, tipo, saldoInicial = saldo });

    [Fact]
    public async Task PostCuenta_DatosValidos_Devuelve201ConLocationYLaCuenta()
    {
        var respuesta = await CrearAsync("2000000001", saldo: 1_500.25m);

        respuesta.StatusCode.Should().Be(HttpStatusCode.Created);
        var creada = await respuesta.Content.ReadFromJsonAsync<CuentaDto>(ApiFactory.Json);
        respuesta.Headers.Location!.AbsolutePath.Should().Be($"/api/v1/cuentas/{creada!.Id}");
        creada.Saldo.Should().Be(1_500.25m);
        creada.Activa.Should().BeTrue();

        var leida = await _cliente.GetFromJsonAsync<CuentaDto>(respuesta.Headers.Location, ApiFactory.Json);
        leida.Should().Be(creada);
    }

    [Fact]
    public async Task PostCuenta_NumeroQueYaExiste_Devuelve409()
    {
        var respuesta = await CrearAsync("1000000001");   // es de la semilla

        respuesta.StatusCode.Should().Be(HttpStatusCode.Conflict);
        var problema = await respuesta.Content.ReadFromJsonAsync<JsonElement>();
        problema.GetProperty("codigo").GetString().Should().Be("cuenta.numero_duplicado");
    }

    [Fact]
    public async Task PostCuenta_DatosInvalidos_Devuelve400ConCadaCampoQueFalla()
    {
        // Sin "tipo" (llega 0 y no es Ahorro ni Corriente), número corto, titular vacío y saldo negativo.
        var respuesta = await _cliente.PostAsJsonAsync("api/v1/cuentas", new { numeroCuenta = "123", titular = "", saldoInicial = -1 });

        respuesta.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var problema = await respuesta.Content.ReadFromJsonAsync<JsonElement>();
        problema.GetProperty("errors").EnumerateObject().Select(e => e.Name)
            .Should().BeEquivalentTo("numeroCuenta", "titular", "tipo", "saldoInicial");
    }

    [Fact]
    public async Task PostCuenta_TipoQueNoExiste_Devuelve400()
    {
        var respuesta = await CrearAsync("2000000002", tipo: "Plazo");

        respuesta.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task PutCuenta_DespuesDeLeerla_BorraLaCacheYElGetDevuelveLoNuevo()
    {
        // Arrange: la cuenta queda en caché con el primer GET.
        var creada = await (await CrearAsync("2000000003", titular: "Nombre Original")).Content.ReadFromJsonAsync<CuentaDto>(ApiFactory.Json);
        var url = $"api/v1/cuentas/{creada!.Id}";
        await _cliente.GetAsync(url);

        // Un cambio hecho directo en la base (sin pasar por la API) no se ve: el GET sale de la caché.
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            await db.Cuentas.Where(c => c.Id == creada.Id).ExecuteUpdateAsync(s => s.SetProperty(c => c.Titular, "Cambio Directo"));
        }
        (await _cliente.GetFromJsonAsync<CuentaDto>(url, ApiFactory.Json))!.Titular.Should().Be("Nombre Original");

        // Act: el PUT por la API sí invalida la caché.
        var put = await _cliente.PutAsJsonAsync(url, new { titular = "Nombre Nuevo", tipo = "Corriente", activa = false });

        // Assert
        put.StatusCode.Should().Be(HttpStatusCode.NoContent);
        var leida = await _cliente.GetFromJsonAsync<CuentaDto>(url, ApiFactory.Json);
        leida!.Titular.Should().Be("Nombre Nuevo");
        leida.Activa.Should().BeFalse();
    }

    [Fact]
    public async Task PutCuenta_SinElCampoActiva_Devuelve400YNoDesactivaLaCuenta()
    {
        var put = await _cliente.PutAsJsonAsync("api/v1/cuentas/3", new { titular = "Ana Rodríguez", tipo = "Ahorro" });

        put.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await _cliente.GetFromJsonAsync<CuentaDto>("api/v1/cuentas/3", ApiFactory.Json))!.Activa.Should().BeTrue();
    }

    [Fact]
    public async Task PutCuenta_IdInexistente_Devuelve404()
    {
        var put = await _cliente.PutAsJsonAsync("api/v1/cuentas/999", new { titular = "Nadie Nadie", tipo = "Ahorro", activa = true });

        put.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task DeleteCuenta_Existente_Devuelve204YDespues404()
    {
        var creada = await (await CrearAsync("2000000004")).Content.ReadFromJsonAsync<CuentaDto>(ApiFactory.Json);
        var url = $"api/v1/cuentas/{creada!.Id}";
        await _cliente.GetAsync(url);   // queda en caché: el DELETE también la tiene que sacar

        (await _cliente.DeleteAsync(url)).StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await _cliente.GetAsync(url)).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await _cliente.DeleteAsync(url)).StatusCode.Should().Be(HttpStatusCode.NotFound);
    }
}
