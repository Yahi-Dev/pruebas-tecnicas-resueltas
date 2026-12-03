// PARA USAR ESTE ARCHIVO
// Qué hace: tests de integración: llaman a la API por HTTP en memoria (controller + servicio + EF InMemory).
// Dónde va: tests/Tests/Productos/
// Depende de: Common/ApiFactory.cs
// Registrar: nada. Correr con: dotnet test

using System.Net;
using System.Net.Http.Json;
using Application.Productos;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Tests.Common;

namespace Tests.Productos;

public class ProductosApiTests : IClassFixture<ApiFactory>
{
    // CAMBIA AQUÍ: la ruta de tu controller.
    private const string Ruta = "/api/productos";
    private readonly HttpClient _cliente;

    public ProductosApiTests(ApiFactory factory)
    {
        _cliente = factory.CreateClient();
    }

    // CAMBIA AQUÍ: un DTO válido de tu entidad. Nombre único para que los tests no choquen entre sí.
    private static CrearProductoDto DtoValido() => new($"Prueba {Guid.NewGuid():N}", "Creado en un test", 100m, 10);

    [Fact]
    public async Task Post_DatosValidos_Devuelve201ConLocationYLuegoSePuedeConsultar()
    {
        // Arrange
        var dto = DtoValido();

        // Act
        var respuesta = await _cliente.PostAsJsonAsync(Ruta, dto);

        // Assert
        respuesta.StatusCode.Should().Be(HttpStatusCode.Created);
        respuesta.Headers.Location.Should().NotBeNull();

        var creado = await respuesta.Content.ReadFromJsonAsync<ProductoDto>();
        var consulta = await _cliente.GetFromJsonAsync<ProductoDto>($"{Ruta}/{creado!.Id}");
        consulta!.Nombre.Should().Be(dto.Nombre);
    }

    [Fact]
    public async Task Post_DatosInvalidos_Devuelve400ConErroresPorCampo()
    {
        // Arrange
        var dto = new CrearProductoDto("", null, 0m, -1);

        // Act
        var respuesta = await _cliente.PostAsJsonAsync(Ruta, dto);

        // Assert
        respuesta.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var problema = await respuesta.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        problema!.Errors.Should().ContainKey("Nombre");
    }

    [Fact]
    public async Task Post_NombreDuplicado_Devuelve409()
    {
        // Arrange
        var dto = DtoValido();
        await _cliente.PostAsJsonAsync(Ruta, dto);

        // Act
        var respuesta = await _cliente.PostAsJsonAsync(Ruta, dto);

        // Assert
        respuesta.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task Get_IdInexistente_Devuelve404()
    {
        // Act
        var respuesta = await _cliente.GetAsync($"{Ruta}/999999");

        // Assert
        respuesta.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Put_YLuegoDelete_Devuelven204()
    {
        // Arrange
        var creado = await (await _cliente.PostAsJsonAsync(Ruta, DtoValido())).Content.ReadFromJsonAsync<ProductoDto>();
        var cambios = new ActualizarProductoDto($"Editado {Guid.NewGuid():N}", null, 50m, 3, true);

        // Act
        var put = await _cliente.PutAsJsonAsync($"{Ruta}/{creado!.Id}", cambios);
        var delete = await _cliente.DeleteAsync($"{Ruta}/{creado.Id}");

        // Assert
        put.StatusCode.Should().Be(HttpStatusCode.NoContent);
        delete.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await _cliente.GetAsync($"{Ruta}/{creado.Id}")).StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Health_Devuelve200()
    {
        // Act
        var respuesta = await _cliente.GetAsync("/health");

        // Assert
        respuesta.StatusCode.Should().Be(HttpStatusCode.OK);
    }
}
