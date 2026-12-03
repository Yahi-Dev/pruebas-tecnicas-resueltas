// PARA USAR ESTE ARCHIVO
// Qué hace: endpoints REST de cuentas en api/v1/cuentas. No tiene lógica: llama al servicio y traduce el Result
//           a 200/201/204 o a ProblemDetails (404/409). El 400 de validación lo responde [ApiController] solo.
// Dónde va: Controllers/
// Depende de: ICuentaService, Result/Error, DTOs de Application/Cuentas.
// VA CONECTADO CON: Configuracion/ExtensionesServicios.cs (AddVersionadoConSwagger), por [ApiVersion] y la ruta.

using Asp.Versioning;
using Cuentas.Api.Application.Comun;
using Cuentas.Api.Application.Cuentas;
using Microsoft.AspNetCore.Mvc;

namespace Cuentas.Api.Controllers;

[ApiController]
[ApiVersion("1.0")]
// CAMBIA AQUÍ: el recurso de la ruta (cuentas → clientes, prestamos...). {version:apiVersion} pone el "v1".
[Route("api/v{version:apiVersion}/cuentas")]
public class CuentasController(ICuentaService servicio) : ControllerBase
{
    // GET api/v1/cuentas?pagina=1&tamanoPagina=10&titular=texto&tipo=Ahorro&activa=true
    [HttpGet]
    [ProducesResponseType<PaginaResultado<CuentaDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PaginaResultado<CuentaDto>>> Listar([FromQuery] CuentaFiltro filtro, CancellationToken ct) =>
        Ok(await servicio.ListarAsync(filtro, ct));

    [HttpGet("{id:int}")]
    [ProducesResponseType<CuentaDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CuentaDto>> ObtenerPorId(int id, CancellationToken ct)
    {
        var resultado = await servicio.ObtenerPorIdAsync(id, ct);
        return resultado.EsExitoso ? Ok(resultado.Valor) : Problema(resultado.Error);
    }

    [HttpPost]
    [ProducesResponseType<CuentaDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<CuentaDto>> Crear(CrearCuentaDto dto, CancellationToken ct)
    {
        var resultado = await servicio.CrearAsync(dto, ct);
        if (!resultado.EsExitoso)
            return Problema(resultado.Error);

        // 201 + cabecera Location: /api/v1/cuentas/{id}
        return CreatedAtAction(nameof(ObtenerPorId), new { id = resultado.Valor.Id }, resultado.Valor);
    }

    [HttpPut("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Actualizar(int id, ActualizarCuentaDto dto, CancellationToken ct)
    {
        var resultado = await servicio.ActualizarAsync(id, dto, ct);
        return resultado.EsExitoso ? NoContent() : Problema(resultado.Error);
    }

    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Eliminar(int id, CancellationToken ct)
    {
        var resultado = await servicio.EliminarAsync(id, ct);
        return resultado.EsExitoso ? NoContent() : Problema(resultado.Error);
    }

    // Traduce el Error del Result a ProblemDetails. El traceId lo agrega AddProblemDetails (Program.cs, PASO 5).
    private ObjectResult Problema(Error error)
    {
        var (status, titulo) = error.Tipo switch
        {
            TipoError.NoEncontrado => (StatusCodes.Status404NotFound, "Recurso no encontrado"),
            TipoError.Conflicto => (StatusCodes.Status409Conflict, "Conflicto con un recurso existente"),
            _ => (StatusCodes.Status400BadRequest, "Solicitud inválida")
        };

        var problema = ProblemDetailsFactory.CreateProblemDetails(HttpContext, status, titulo, detail: error.Mensaje);
        problema.Extensions["codigo"] = error.Codigo;
        return new ObjectResult(problema) { StatusCode = status };
    }
}
