// PARA USAR ESTE ARCHIVO
// Qué hace: el controller queda delgado: arma el Command o la Query, lo manda con ISender y devuelve el resultado.
//           No sabe de la base, ni de validaciones, ni de logs: eso lo hacen los handlers y los behaviors.
//   GET  api/cuentas?titular=&pagina=&tamanoPagina=   listado paginado
//   GET  api/cuentas/{id}                             detalle con los últimos movimientos
//   POST api/cuentas                                  abrir cuenta (201)
//   POST api/cuentas/{id}/depositos                   depositar
//   POST api/cuentas/{id}/retiros                     retirar (422 si no alcanza el saldo)
// Dónde va: Controllers/

using Cuentas.Api.Cuentas;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace Cuentas.Api.Controllers;

[ApiController]
[Route("api/cuentas")]
public class CuentasController(ISender mediator) : ControllerBase
{
    [HttpGet]
    public Task<ResultadoPaginado<CuentaDto>> Listar([FromQuery] ListarCuentasQuery consulta, CancellationToken ct) =>
        mediator.Send(consulta, ct);

    [HttpGet("{id:int}")]
    public Task<CuentaDetalleDto> Obtener(int id, CancellationToken ct) =>
        mediator.Send(new ObtenerCuentaQuery(id), ct);

    [HttpPost]
    [ProducesResponseType(typeof(CuentaDto), StatusCodes.Status201Created)]
    public async Task<IActionResult> Abrir(AbrirCuentaCommand comando, CancellationToken ct)
    {
        var cuenta = await mediator.Send(comando, ct);
        return CreatedAtAction(nameof(Obtener), new { id = cuenta.Id }, cuenta);
    }

    [HttpPost("{id:int}/depositos")]
    public Task<CuentaDto> Depositar(int id, OperacionRequest cuerpo, CancellationToken ct) =>
        mediator.Send(new DepositarCommand(id, cuerpo.Monto, cuerpo.Descripcion), ct);

    [HttpPost("{id:int}/retiros")]
    public Task<CuentaDto> Retirar(int id, OperacionRequest cuerpo, CancellationToken ct) =>
        mediator.Send(new RetirarCommand(id, cuerpo.Monto, cuerpo.Descripcion), ct);
}

// El cuerpo de depósitos y retiros: el id de la cuenta va en la ruta.
public sealed record OperacionRequest(decimal Monto, string? Descripcion);
