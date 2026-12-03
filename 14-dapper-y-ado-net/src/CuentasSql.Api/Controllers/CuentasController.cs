// PARA USAR ESTE ARCHIVO
// Qué hace: endpoints del CRUD de cuentas y de la transferencia. No sabe si por debajo hay ADO.NET o Dapper: solo usa
//           ICuentasRepositorio. Los errores de negocio los responde Errores/ManejadorErrores.cs.
//   GET    api/cuentas?titular=ana&soloActivas=true
//   GET    api/cuentas/{id}
//   POST   api/cuentas                 -> 201 (409 si el número ya existe)
//   PUT    api/cuentas/{id}            -> 204 / 404
//   DELETE api/cuentas/{id}            -> 204 / 404 / 409 (tiene movimientos)
//   POST   api/transferencias          -> 200 / 404 / 422 ({ "usarProcedimiento": true } la hace con sp_Transferir)
// Dónde va: Controllers/

using CuentasSql.Api.Datos;
using Microsoft.AspNetCore.Mvc;

namespace CuentasSql.Api.Controllers;

[ApiController]
[Route("api/cuentas")]
public class CuentasController(ICuentasRepositorio repositorio) : ControllerBase
{
    [HttpGet]
    public async Task<IReadOnlyList<Cuenta>> Buscar([FromQuery] string? titular, [FromQuery] bool soloActivas, CancellationToken ct) =>
        await repositorio.BuscarAsync(titular, soloActivas, ct);

    [HttpGet("{id:int}")]
    public async Task<ActionResult<Cuenta>> Obtener(int id, CancellationToken ct) =>
        await repositorio.ObtenerAsync(id, ct) is { } cuenta ? cuenta : NotFound();

    [HttpPost]
    public async Task<ActionResult<Cuenta>> Crear(CrearCuentaRequest datos, CancellationToken ct)
    {
        var id = await repositorio.CrearAsync(datos, ct);
        return CreatedAtAction(nameof(Obtener), new { id }, await repositorio.ObtenerAsync(id, ct));
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Actualizar(int id, ActualizarCuentaRequest datos, CancellationToken ct) =>
        await repositorio.ActualizarAsync(id, datos, ct) ? NoContent() : NotFound();

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Eliminar(int id, CancellationToken ct) =>
        await repositorio.EliminarAsync(id, ct) ? NoContent() : NotFound();
}

[ApiController]
[Route("api/transferencias")]
public class TransferenciasController(ICuentasRepositorio repositorio) : ControllerBase
{
    [HttpPost]
    public async Task<ActionResult<TransferenciaResponse>> Transferir(TransferenciaRequest datos, CancellationToken ct)
    {
        if (datos.UsarProcedimiento)
            await repositorio.TransferirConProcedimientoAsync(datos.OrigenId, datos.DestinoId, datos.Monto, ct);
        else
            await repositorio.TransferirAsync(datos.OrigenId, datos.DestinoId, datos.Monto, ct);

        // Los saldos después de la transferencia, para verla sin otro GET.
        var origen = await repositorio.ObtenerAsync(datos.OrigenId, ct);
        var destino = await repositorio.ObtenerAsync(datos.DestinoId, ct);
        return Ok(new TransferenciaResponse(origen!, destino!));
    }
}
