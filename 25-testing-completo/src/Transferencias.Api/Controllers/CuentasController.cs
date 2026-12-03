// PARA USAR ESTE ARCHIVO
// Qué hace: alta y consulta de cuentas: POST 201 con Location, 400 por campo, 409 número repetido; GET 200 o 404.
// Dónde va: Controllers/
// OJO: CRUD simple que usa el AppDbContext directo: no hay lógica que aislar, así que se prueba con integración
//      (Integracion/CuentasApiTests.cs) y no con unitarios.

using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Transferencias.Api.Application;
using Transferencias.Api.Domain;
using Transferencias.Api.Infrastructure;

namespace Transferencias.Api.Controllers;

[ApiController]
[Route("api/cuentas")]
public class CuentasController(AppDbContext db) : ControllerBase
{
    [HttpGet("{id:int}")]
    public async Task<ActionResult<CuentaDto>> ObtenerPorId(int id, CancellationToken ct)
    {
        var cuenta = await db.Cuentas.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id, ct);
        if (cuenta is null)
            return Problem(statusCode: StatusCodes.Status404NotFound, title: "No encontrado", detail: $"No existe la cuenta {id}.");

        return ADto(cuenta);
    }

    [HttpPost]
    public async Task<ActionResult<CuentaDto>> Crear(CrearCuentaDto dto, CancellationToken ct)
    {
        if (await db.Cuentas.AnyAsync(c => c.NumeroCuenta == dto.NumeroCuenta, ct))
            return Problem(statusCode: StatusCodes.Status409Conflict, title: "Número de cuenta repetido",
                detail: $"Ya existe la cuenta {dto.NumeroCuenta}.");

        var cuenta = new Cuenta
        {
            NumeroCuenta = dto.NumeroCuenta,
            Titular = dto.Titular.Trim(),
            Email = dto.Email.Trim(),
            Saldo = dto.SaldoInicial
        };
        db.Cuentas.Add(cuenta);
        await db.SaveChangesAsync(ct);

        // 201 + header Location: http://.../api/cuentas/{id}.
        // OJO: si la acción se llamara ObtenerPorIdAsync, nameof(...) no la encuentra (MVC le quita el "Async")
        //      y sale "No route matches the supplied values.".
        return CreatedAtAction(nameof(ObtenerPorId), new { id = cuenta.Id }, ADto(cuenta));
    }

    private static CuentaDto ADto(Cuenta c) => new(c.Id, c.NumeroCuenta, c.Titular, c.Email, c.Saldo);
}
