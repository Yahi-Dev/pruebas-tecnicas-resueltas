// PARA USAR ESTE ARCHIVO
// Qué hace: los endpoints. Las cuentas se buscan por su número (la identidad que conoce el negocio), no por el Id.
//           Cada acción le pasa el pedido al caso de uso; las reglas rotas salen como excepciones y ManejadorErrores
//           las convierte en 404 o 422.
// Dónde va: Banca.Api/Controllers/

using Banca.Api.Aplicacion;
using Microsoft.AspNetCore.Mvc;

namespace Banca.Api.Controllers;

[ApiController]
[Route("api")]
public class CuentasController(CuentasService servicio) : ControllerBase
{
    [HttpGet("cuentas/{numero}")]
    public Task<CuentaDetalleDto> Obtener(string numero, CancellationToken ct) => servicio.ObtenerAsync(numero, ct);

    [HttpPost("cuentas")]
    public async Task<ActionResult<CuentaDto>> Abrir(AbrirCuentaRequest datos, CancellationToken ct)
    {
        var cuenta = await servicio.AbrirAsync(datos, ct);
        return CreatedAtAction(nameof(Obtener), new { numero = cuenta.Numero }, cuenta);
    }

    [HttpPost("cuentas/{numero}/depositos")]
    public Task<CuentaDto> Depositar(string numero, OperacionRequest datos, CancellationToken ct) =>
        servicio.DepositarAsync(numero, datos, ct);

    [HttpPost("cuentas/{numero}/retiros")]
    public Task<CuentaDto> Retirar(string numero, OperacionRequest datos, CancellationToken ct) =>
        servicio.RetirarAsync(numero, datos, ct);

    [HttpPost("cuentas/{numero}/bloqueo")]
    public Task<CuentaDto> Bloquear(string numero, BloqueoRequest datos, CancellationToken ct) =>
        servicio.BloquearAsync(numero, datos, ct);

    [HttpPost("transferencias")]
    public Task<TransferenciaDto> Transferir(TransferenciaRequest datos, CancellationToken ct) =>
        servicio.TransferirAsync(datos, ct);
}
