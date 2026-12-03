// PARA USAR ESTE ARCHIVO
// Qué hace: tests de integración del CRUD por HTTP (controller + vistas Razor + EF Core con SQLite en memoria),
//           incluido el token antiforgery de los POST.
// Dónde va: tests/ClientesMvc.Tests/
// Depende de: Comun/MvcFactory.cs y Comun/Formularios.cs.
// OJO: los tests de esta clase comparten la base; cada uno crea sus propios clientes con una cédula nueva.

using System.Net;
using ClientesMvc.Data;
using ClientesMvc.Tests.Comun;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace ClientesMvc.Tests;

public class ClientesControllerTests : IClassFixture<MvcFactory>
{
    private readonly MvcFactory _factory;
    private readonly HttpClient _cliente;

    public ClientesControllerTests(MvcFactory factory)
    {
        _factory = factory;
        // AllowAutoRedirect = false para poder revisar el 302 del patrón Post/Redirect/Get.
        _cliente = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
    }

    // CAMBIA AQUÍ: los campos del formulario de tu ViewModel (los nombres son los del atributo name de cada input).
    private static Dictionary<string, string> CamposValidos(string cedula) => new()
    {
        ["Nombre"] = "Prueba",
        ["Apellido"] = "Integración",
        ["Cedula"] = cedula,
        ["Email"] = "prueba@example.com",
        ["Telefono"] = "809-555-0199",
        ["FechaNacimiento"] = "1990-05-17",
        ["Activo"] = "true"
    };

    private static string CedulaNueva() => Random.Shared.NextInt64(10_000_000_000, 99_999_999_999).ToString();

    private int BuscarId(string cedula)
    {
        using var scope = _factory.Services.CreateScope();
        return scope.ServiceProvider.GetRequiredService<AppDbContext>().Clientes.Single(c => c.Cedula == cedula).Id;
    }

    [Fact]
    public async Task Index_SinFiltro_Devuelve200ConLaPrimeraPagina()
    {
        // Act
        var respuesta = await _cliente.GetAsync("/");

        // Assert
        respuesta.StatusCode.Should().Be(HttpStatusCode.OK);
        var html = await respuesta.Content.ReadAsStringAsync();
        html.Should().Contain("Rosa Castillo").And.Contain("página 1 de");
    }

    [Fact]
    public async Task Index_BuscarApellidoEnMinusculas_FiltraLosResultados()
    {
        // Act
        var html = await _cliente.GetStringAsync("/Clientes?buscar=santana");

        // Assert
        html.Should().Contain("Pedro Santana").And.NotContain("Rosa Castillo");
    }

    [Fact]
    public async Task Index_BuscarCedulaConGuiones_EncuentraAlCliente()
    {
        // Act
        var html = await _cliente.GetStringAsync("/Clientes?buscar=001-0000003-3");

        // Assert
        html.Should().Contain("Carmen Díaz").And.Contain("1 cliente(s)");
    }

    [Fact]
    public async Task Create_DatosValidos_RedirigeAlIndexYMuestraMensajeDeExito()
    {
        // Arrange
        var cedula = CedulaNueva();

        // Act
        var respuesta = await Formularios.EnviarAsync(_cliente, "/Clientes/Create", "/Clientes/Create", CamposValidos(cedula));

        // Assert
        respuesta.StatusCode.Should().Be(HttpStatusCode.Redirect);
        var paginaSiguiente = await _cliente.GetStringAsync(respuesta.Headers.Location);
        paginaSiguiente.Should().Contain("Cliente Prueba Integración creado.");
        BuscarId(cedula).Should().BePositive();
    }

    [Fact]
    public async Task Create_DatosInvalidos_VuelveALaVistaConLosErrores()
    {
        // Arrange: nombre vacío, cédula corta, correo inválido y menor de edad.
        var campos = CamposValidos("123");
        campos["Nombre"] = "";
        campos["Email"] = "no-es-un-correo";
        campos["FechaNacimiento"] = DateTime.Today.AddYears(-10).ToString("yyyy-MM-dd");

        // Act
        var respuesta = await Formularios.EnviarAsync(_cliente, "/Clientes/Create", "/Clientes/Create", campos);

        // Assert: 200 con el mismo formulario (no redirige) y un mensaje por campo.
        respuesta.StatusCode.Should().Be(HttpStatusCode.OK);
        var html = await respuesta.Content.ReadAsStringAsync();
        html.Should().Contain("El nombre es obligatorio.")
            .And.Contain("La cédula tiene 11 dígitos")
            .And.Contain("El correo no tiene un formato válido.")
            .And.Contain("El cliente debe tener al menos 18 años.")
            .And.Contain("value=\"no-es-un-correo\""); // conserva lo que escribió el usuario
    }

    [Fact]
    public async Task Create_CedulaDuplicadaConGuiones_MuestraElErrorEnLaCedula()
    {
        // Arrange: 001-0000001-7 es la cédula de Ana Pérez en DatosSemilla (guardada como 00100000017).
        var campos = CamposValidos("001-0000001-7");

        // Act
        var respuesta = await Formularios.EnviarAsync(_cliente, "/Clientes/Create", "/Clientes/Create", campos);

        // Assert
        respuesta.StatusCode.Should().Be(HttpStatusCode.OK);
        (await respuesta.Content.ReadAsStringAsync()).Should().Contain("Ya existe un cliente con esa cédula.");
    }

    [Fact]
    public async Task Create_SinTokenAntiforgery_Devuelve400()
    {
        // Act: POST directo, sin pasar por el formulario.
        var respuesta = await _cliente.PostAsync("/Clientes/Create", new FormUrlEncodedContent(CamposValidos(CedulaNueva())));

        // Assert
        respuesta.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Edit_CambiarTelefono_GuardaYRedirige()
    {
        // Arrange
        var cedula = CedulaNueva();
        await Formularios.EnviarAsync(_cliente, "/Clientes/Create", "/Clientes/Create", CamposValidos(cedula));
        var id = BuscarId(cedula);
        var campos = CamposValidos(cedula);
        campos["Id"] = id.ToString();
        campos["Telefono"] = "829-555-0177";

        // Act
        var respuesta = await Formularios.EnviarAsync(_cliente, $"/Clientes/Edit/{id}", $"/Clientes/Edit/{id}", campos);

        // Assert
        respuesta.StatusCode.Should().Be(HttpStatusCode.Redirect);
        (await _cliente.GetStringAsync($"/Clientes/Details/{id}")).Should().Contain("829-555-0177");
    }

    [Fact]
    public async Task Delete_ConConfirmacion_EliminaYRedirige()
    {
        // Arrange
        var cedula = CedulaNueva();
        await Formularios.EnviarAsync(_cliente, "/Clientes/Create", "/Clientes/Create", CamposValidos(cedula));
        var id = BuscarId(cedula);

        // Act: GET muestra la confirmación (con el token); el POST borra.
        var respuesta = await Formularios.EnviarAsync(_cliente, $"/Clientes/Delete/{id}", $"/Clientes/Delete/{id}", []);

        // Assert
        respuesta.StatusCode.Should().Be(HttpStatusCode.Redirect);
        (await _cliente.GetAsync($"/Clientes/Details/{id}")).StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Details_IdInexistente_Devuelve404()
    {
        // Act
        var respuesta = await _cliente.GetAsync("/Clientes/Details/999999");

        // Assert
        respuesta.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }
}
