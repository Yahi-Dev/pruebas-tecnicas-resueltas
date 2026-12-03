// PARA USAR ESTE ARCHIVO
// Qué hace: POST api/transferencias. Llama al servicio y traduce el Result a código HTTP con ProblemDetails.
// Dónde va: Controllers/
// Depende de: ITransferenciaService, CrearTransferenciaDto, ComprobanteDto, Result/TipoError.
// Registrar: builder.Services.AddControllers(); y app.MapControllers(); en Program.cs

using Microsoft.AspNetCore.Mvc;
using Transferencias.Api.Application.Common;
using Transferencias.Api.Application.Transferencias;

namespace Transferencias.Api.Controllers;

[ApiController]
[Route("api/transferencias")]
public class TransferenciasController : ControllerBase
{
    private readonly ITransferenciaService _servicio;

    public TransferenciasController(ITransferenciaService servicio) => _servicio = servicio;

    [HttpPost]
    [ProducesResponseType(typeof(ComprobanteDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Transferir(CrearTransferenciaDto dto, CancellationToken ct)
    {
        var resultado = await _servicio.TransferirAsync(dto, ct);

        // 200 y no 201: no hay GET de la transferencia para el Location. Si lo agregas, usa CreatedAtAction.
        if (resultado.EsExitoso)
            return Ok(resultado.Valor);

        // CAMBIA AQUÍ: un código HTTP por cada TipoError (por qué cada uno: ver README).
        var codigo = resultado.Error switch
        {
            TipoError.Validacion => StatusCodes.Status400BadRequest,
            TipoError.NoEncontrado => StatusCodes.Status404NotFound,
            TipoError.Conflicto => StatusCodes.Status409Conflict,
            TipoError.SaldoInsuficiente => StatusCodes.Status422UnprocessableEntity,
            _ => StatusCodes.Status500InternalServerError
        };

        return Problem(detail: resultado.Mensaje, statusCode: codigo);
    }
}
