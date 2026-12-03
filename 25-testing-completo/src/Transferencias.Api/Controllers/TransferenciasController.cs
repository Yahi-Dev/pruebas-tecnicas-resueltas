// PARA USAR ESTE ARCHIVO
// Qué hace: POST api/transferencias (201 con Location) y GET api/transferencias/{id}.
// Dónde va: Controllers/
// VA CONECTADO CON: Application/TransferenciaService.cs. Los errores de negocio salen como ErrorNegocioException
//                   y los traduce Configuracion/ManejadorErrores.cs (400, 404, 422 o 503).

using Microsoft.AspNetCore.Mvc;
using Transferencias.Api.Application;

namespace Transferencias.Api.Controllers;

[ApiController]
[Route("api/transferencias")]
public class TransferenciasController(ITransferenciaService servicio) : ControllerBase
{
    [HttpPost]
    public async Task<ActionResult<TransferenciaDto>> Crear(CrearTransferenciaDto dto, CancellationToken ct)
    {
        var transferencia = await servicio.TransferirAsync(dto, ct);
        return CreatedAtAction(nameof(ObtenerPorId), new { id = transferencia.Id }, transferencia);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<TransferenciaDto>> ObtenerPorId(int id, CancellationToken ct)
    {
        var transferencia = await servicio.ObtenerAsync(id, ct);
        if (transferencia is null)
            return Problem(statusCode: StatusCodes.Status404NotFound, title: "No encontrado", detail: $"No existe la transferencia {id}.");

        return transferencia;
    }
}
