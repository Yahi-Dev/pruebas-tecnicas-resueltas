// PARA USAR ESTE ARCHIVO
// Qué hace: endpoints de cuentas: listar, obtener por id, buscar por titular, depositar, retirar y saldo en dólares.
// Dónde va: Controllers/
// Depende de: AppDbContext, IAuditoriaService, ITasaCambioService, Dtos/CuentaDtos.cs.
// Registrar: builder.Services.AddControllers(); y app.MapControllers(); en Program.cs

using CuentasApi.Data;
using CuentasApi.Dtos;
using CuentasApi.Models;
using CuentasApi.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CuentasApi.Controllers;

[ApiController]
[Route("api/cuentas")]
public class CuentasController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly IAuditoriaService _auditoria;
    private readonly ITasaCambioService _tasaCambio;

    public CuentasController(AppDbContext db, IAuditoriaService auditoria, ITasaCambioService tasaCambio)
    {
        _db = db;
        _auditoria = auditoria;
        _tasaCambio = tasaCambio;
    }

    [HttpGet]
    public IActionResult Listar()
    {
        var cuentas = _db.Cuentas.ToList();
        var resultado = new List<CuentaResumenDto>();

        foreach (var cuenta in cuentas)
        {
            var cliente = _db.Clientes.First(c => c.Id == cuenta.ClienteId);
            var ultimas = _db.Transacciones
                .Where(t => t.CuentaId == cuenta.Id)
                .OrderByDescending(t => t.Fecha)
                .Take(3)
                .Select(t => new TransaccionDto(t.Id, t.Tipo, t.Monto, t.Fecha))
                .ToList();

            resultado.Add(new CuentaResumenDto(cuenta.Id, cuenta.Numero, cuenta.Saldo, cliente.Nombre, ultimas));
        }

        return Ok(resultado);
    }

    [HttpGet("{id:int}")]
    public IActionResult ObtenerPorId(int id)
    {
        var cuenta = _db.Cuentas.Include(c => c.Cliente).FirstOrDefault(c => c.Id == id);
        return Ok(new CuentaDetalleDto(cuenta.Id, cuenta.Numero, cuenta.Saldo, cuenta.Cliente.Nombre));
    }

    [HttpGet("buscar")]
    public IActionResult Buscar(string titular)
    {
        var sql = "SELECT c.* FROM Cuentas c INNER JOIN Clientes cl ON cl.Id = c.ClienteId " +
                  "WHERE cl.Nombre LIKE '%" + titular + "%'";

        var cuentas = _db.Cuentas.FromSqlRaw(sql).Include(c => c.Cliente).ToList();

        return Ok(cuentas.Select(c => new CuentaDetalleDto(c.Id, c.Numero, c.Saldo, c.Cliente.Nombre)));
    }

    [HttpPost("{id:int}/depositar")]
    public async Task<IActionResult> Depositar(int id, MovimientoDto dto)
    {
        if (dto.Monto <= 0)
            return Ok(new { error = "El monto debe ser mayor que cero" });

        var cuenta = await _db.Cuentas.FindAsync(id);
        if (cuenta == null)
            return BadRequest("La cuenta no existe");

        cuenta.Saldo += dto.Monto;
        _db.Transacciones.Add(new Transaccion { CuentaId = id, Tipo = "Deposito", Monto = dto.Monto, Fecha = DateTime.UtcNow });
        await _db.SaveChangesAsync();

        _auditoria.Registrar($"Deposito de {dto.Monto} en la cuenta {id}");

        return Ok(new MovimientoResultadoDto(cuenta.Id, cuenta.Saldo));
    }

    [HttpPost("{id:int}/retirar")]
    public async Task<IActionResult> Retirar(int id, MovimientoDto dto)
    {
        if (dto.Monto <= 0)
            return Ok(new { error = "El monto debe ser mayor que cero" });

        var cuenta = await _db.Cuentas.FindAsync(id);
        if (cuenta == null)
            return BadRequest("La cuenta no existe");

        if (cuenta.Saldo < dto.Monto)
            return Ok(new { error = "Saldo insuficiente" });

        cuenta.Saldo -= dto.Monto;
        _db.Transacciones.Add(new Transaccion { CuentaId = id, Tipo = "Retiro", Monto = -dto.Monto, Fecha = DateTime.UtcNow });
        await _db.SaveChangesAsync();

        _auditoria.Registrar($"Retiro de {dto.Monto} en la cuenta {id}");

        return Ok(new MovimientoResultadoDto(cuenta.Id, cuenta.Saldo));
    }

    [HttpGet("{id:int}/saldo-usd")]
    public IActionResult SaldoEnDolares(int id)
    {
        var cuenta = _db.Cuentas.Find(id);
        if (cuenta == null)
            return NotFound();

        var tasa = _tasaCambio.ObtenerTasaUsdAsync().Result;
        var saldoUsd = tasa > 0 ? Math.Round(cuenta.Saldo / tasa, 2) : 0;

        return Ok(new SaldoUsdDto(cuenta.Id, cuenta.Saldo, tasa, saldoUsd));
    }
}
