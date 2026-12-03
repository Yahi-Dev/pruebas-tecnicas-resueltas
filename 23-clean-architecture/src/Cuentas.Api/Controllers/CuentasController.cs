// PARA USAR ESTE ARCHIVO
// Qué hace: los endpoints de cuentas. Cada acción es una línea: le pasa el pedido al caso de uso y devuelve lo que
//           responde. Los errores salen como excepciones y ManejadorErrores los convierte en 400, 404 o 422.
// Dónde va: Cuentas.Api/Controllers/
// Por qué así: el controller solo sabe de HTTP (rutas, verbos, 201 con Location). Nada de DbContext ni de reglas:
//              el test Arquitectura/CapasTests.cs falla si un controller recibe algo de Infrastructure.
// VA CONECTADO CON: Cuentas.Application/Cuentas/CuentaService.cs.

using Cuentas.Application.Cuentas;
using Microsoft.AspNetCore.Mvc;

namespace Cuentas.Api.Controllers;

[ApiController]
[Route("api/cuentas")]
public class CuentasController(ICuentaService servicio) : ControllerBase
{
    // GET api/cuentas?titular=ana&pagina=1&tamanoPagina=20
    [HttpGet]
    public Task<PaginaDto<CuentaDto>> Listar(string? titular, int pagina = 1, int tamanoPagina = 20, CancellationToken ct = default) =>
        servicio.ListarAsync(titular, pagina, tamanoPagina, ct);

    [HttpGet("{id:int}")]
    public Task<CuentaDetalleDto> Obtener(int id, CancellationToken ct) => servicio.ObtenerAsync(id, ct);

    [HttpPost]
    public async Task<ActionResult<CuentaDto>> Abrir(AbrirCuentaDto datos, CancellationToken ct)
    {
        var cuenta = await servicio.AbrirAsync(datos, ct);
        return CreatedAtAction(nameof(Obtener), new { id = cuenta.Id }, cuenta);
    }

    [HttpPost("{id:int}/depositos")]
    public Task<CuentaDto> Depositar(int id, OperacionDto datos, CancellationToken ct) => servicio.DepositarAsync(id, datos, ct);

    [HttpPost("{id:int}/retiros")]
    public Task<CuentaDto> Retirar(int id, OperacionDto datos, CancellationToken ct) => servicio.RetirarAsync(id, datos, ct);
}
