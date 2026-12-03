// PARA USAR ESTE ARCHIVO
// Qué hace: guarda en la tabla Auditorias un registro de cada movimiento de dinero.
// Dónde va: Services/
// Depende de: AppDbContext.
// Registrar: builder.Services.AddScoped<IAuditoriaService, AuditoriaService>(); en Program.cs

using CuentasApi.Data;
using CuentasApi.Models;

namespace CuentasApi.Services;

public interface IAuditoriaService
{
    Task RegistrarAsync(string accion, CancellationToken ct = default);
}

public class AuditoriaService : IAuditoriaService
{
    private readonly AppDbContext _db;

    public AuditoriaService(AppDbContext db)
    {
        _db = db;
    }

    // OJO (error 1): antes era "public async void Registrar(...)". Con async void nadie puede esperar el método:
    // la respuesta salía antes de guardar, el DbContext se usaba en paralelo con el controlador y, si fallaba,
    // la excepción no la atrapaba ningún try/catch y tumbaba el proceso. Regla: async Task siempre
    // (async void solo en manejadores de eventos) y el que llama hace await.
    // VA CONECTADO CON: Controllers/CuentasController.cs, Depositar y Retirar (await dentro de la transacción).
    public async Task RegistrarAsync(string accion, CancellationToken ct = default)
    {
        _db.Auditorias.Add(new Auditoria { Accion = accion, Fecha = DateTime.UtcNow });
        await _db.SaveChangesAsync(ct);
    }
}
