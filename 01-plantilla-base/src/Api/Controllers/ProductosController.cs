// PARA USAR ESTE ARCHIVO
// Qué hace: endpoints CRUD de Producto. Solo traduce HTTP <-> servicio; la lógica está en ProductoService.
// Dónde va: src/Api/Controllers/
// Depende de: IProductoService, Api/Common/ResultExtensions.cs (método Problema).
// Registrar: nada (MapControllers lo encuentra), pero IProductoService sí tiene que estar en Program.cs.

using Api.Common;
using Application.Productos;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers;

// CAMBIA AQUÍ: el nombre de la clase define la ruta. ProductosController -> /api/productos
[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class ProductosController : ControllerBase
{
    private readonly IProductoService _service;

    public ProductosController(IProductoService service)
    {
        _service = service;
    }

    /// <summary>Lista los productos. Filtro opcional por nombre.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(List<ProductoDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<ProductoDto>>> Listar([FromQuery] string? nombre, CancellationToken ct)
    {
        return Ok(await _service.ListarAsync(nombre, ct));
    }

    /// <summary>Obtiene un producto por id.</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(ProductoDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Obtener(int id, CancellationToken ct)
    {
        var resultado = await _service.ObtenerAsync(id, ct);
        return resultado.EsExito ? Ok(resultado.Valor) : this.Problema(resultado.Error!);
    }

    /// <summary>Crea un producto.</summary>
    [HttpPost]
    [ProducesResponseType(typeof(ProductoDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Crear(CrearProductoDto dto, CancellationToken ct)
    {
        var resultado = await _service.CrearAsync(dto, ct);
        if (!resultado.EsExito)
            return this.Problema(resultado.Error!);

        // 201 + header Location: /api/productos/{id}
        return CreatedAtAction(nameof(Obtener), new { id = resultado.Valor!.Id }, resultado.Valor);
    }

    /// <summary>Actualiza un producto.</summary>
    [HttpPut("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Actualizar(int id, ActualizarProductoDto dto, CancellationToken ct)
    {
        var resultado = await _service.ActualizarAsync(id, dto, ct);
        return resultado.EsExito ? NoContent() : this.Problema(resultado.Error!);
    }

    /// <summary>Elimina un producto.</summary>
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Eliminar(int id, CancellationToken ct)
    {
        var resultado = await _service.EliminarAsync(id, ct);
        return resultado.EsExito ? NoContent() : this.Problema(resultado.Error!);
    }
}
