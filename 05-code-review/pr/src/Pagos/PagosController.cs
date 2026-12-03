using Microsoft.AspNetCore.Mvc;
using Pagos.Models;

namespace Pagos;

[ApiController]
[Route("api/[controller]")]
public class PagosController : ControllerBase
{
    private readonly PagoService _pagoService;

    public PagosController(PagoService pagoService)
    {
        _pagoService = pagoService;
    }

    [HttpPost]
    public IActionResult Pagar([FromBody] PagoRequest request)
    {
        var ok = _pagoService.ProcesarPago(request.ClienteId, request.PrestamoId, request.NumeroTarjeta,
            request.Cvv, request.Vencimiento, request.TipoTarjeta, request.Monto);

        if (ok)
        {
            return Ok("Pago procesado correctamente");
        }

        return Ok("No se pudo procesar el pago");
    }

    [HttpGet("{clienteId}")]
    public IActionResult Historial(int clienteId)
    {
        var pagos = _pagoService.ObtenerHistorial(clienteId);
        return Ok(pagos);
    }
}
