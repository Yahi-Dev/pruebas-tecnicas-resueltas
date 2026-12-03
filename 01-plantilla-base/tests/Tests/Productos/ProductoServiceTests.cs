// PARA USAR ESTE ARCHIVO
// Qué hace: tests unitarios de ProductoService. Se mockea el repositorio (Moq) y se usan los validadores reales.
// Dónde va: tests/Tests/Productos/
// Depende de: Application/Productos (servicio, DTOs, validadores, repositorio).
// Registrar: nada. Correr con: dotnet test

using Application.Common;
using Application.Productos;
using Domain.Entities;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace Tests.Productos;

public class ProductoServiceTests
{
    private readonly Mock<IProductoRepository> _repositorio = new();
    private readonly ProductoService _service;

    public ProductoServiceTests()
    {
        // OJO: los validadores NO se mockean: son lógica pura y rápida, se prueban de verdad.
        _service = new ProductoService(
            _repositorio.Object,
            new CrearProductoValidator(),
            new ActualizarProductoValidator(),
            NullLogger<ProductoService>.Instance);
    }

    [Fact]
    public async Task CrearAsync_DatosValidos_GuardaYDevuelveElProducto()
    {
        // Arrange
        // CAMBIA AQUÍ: datos válidos de tu entidad.
        var dto = new CrearProductoDto("Libreta de ahorro", "Libreta física", 200m, 50);
        _repositorio.Setup(r => r.ExisteNombreAsync(dto.Nombre, null, It.IsAny<CancellationToken>())).ReturnsAsync(false);

        // Act
        var resultado = await _service.CrearAsync(dto, CancellationToken.None);

        // Assert
        resultado.EsExito.Should().BeTrue();
        resultado.Valor!.Nombre.Should().Be("Libreta de ahorro");
        _repositorio.Verify(r => r.AgregarAsync(It.Is<Producto>(p => p.Nombre == "Libreta de ahorro"), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CrearAsync_DatosInvalidos_DevuelveErrorDeValidacionYNoGuarda()
    {
        // Arrange
        var dto = new CrearProductoDto("", null, 0m, -1);

        // Act
        var resultado = await _service.CrearAsync(dto, CancellationToken.None);

        // Assert
        resultado.EsExito.Should().BeFalse();
        resultado.Error!.Tipo.Should().Be(TipoError.Validacion);
        resultado.Error.Detalles.Should().ContainKeys("Nombre", "Precio", "Stock");
        _repositorio.Verify(r => r.AgregarAsync(It.IsAny<Producto>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task CrearAsync_NombreDuplicado_DevuelveConflicto()
    {
        // Arrange
        var dto = new CrearProductoDto("Token de seguridad", null, 900m, 10);
        _repositorio.Setup(r => r.ExisteNombreAsync(dto.Nombre, null, It.IsAny<CancellationToken>())).ReturnsAsync(true);

        // Act
        var resultado = await _service.CrearAsync(dto, CancellationToken.None);

        // Assert
        resultado.EsExito.Should().BeFalse();
        resultado.Error!.Tipo.Should().Be(TipoError.Conflicto);
    }

    [Fact]
    public async Task ObtenerAsync_IdInexistente_DevuelveNoEncontrado()
    {
        // Arrange
        _repositorio.Setup(r => r.ObtenerPorIdAsync(99, It.IsAny<CancellationToken>())).ReturnsAsync((Producto?)null);

        // Act
        var resultado = await _service.ObtenerAsync(99, CancellationToken.None);

        // Assert
        resultado.EsExito.Should().BeFalse();
        resultado.Error!.Tipo.Should().Be(TipoError.NoEncontrado);
    }

    [Fact]
    public async Task ActualizarAsync_ProductoExistente_ModificaLosCampos()
    {
        // Arrange
        var producto = new Producto { Id = 1, Nombre = "Viejo", Precio = 10m, Stock = 1 };
        _repositorio.Setup(r => r.ObtenerPorIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(producto);
        var dto = new ActualizarProductoDto("Nuevo", "Desc", 20m, 5, false);

        // Act
        var resultado = await _service.ActualizarAsync(1, dto, CancellationToken.None);

        // Assert
        resultado.EsExito.Should().BeTrue();
        producto.Nombre.Should().Be("Nuevo");
        producto.Precio.Should().Be(20m);
        producto.Activo.Should().BeFalse();
        _repositorio.Verify(r => r.ActualizarAsync(producto, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task EliminarAsync_IdInexistente_DevuelveNoEncontradoYNoElimina()
    {
        // Arrange
        _repositorio.Setup(r => r.ObtenerPorIdAsync(7, It.IsAny<CancellationToken>())).ReturnsAsync((Producto?)null);

        // Act
        var resultado = await _service.EliminarAsync(7, CancellationToken.None);

        // Assert
        resultado.Error!.Tipo.Should().Be(TipoError.NoEncontrado);
        _repositorio.Verify(r => r.EliminarAsync(It.IsAny<Producto>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
