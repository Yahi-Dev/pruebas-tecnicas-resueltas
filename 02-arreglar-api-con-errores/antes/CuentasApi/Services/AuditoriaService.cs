// PARA USAR ESTE ARCHIVO
// Qué hace: guarda en la tabla Auditorias un registro de cada movimiento de dinero.
// Dónde va: Services/
// Depende de: AppDbContext.
// Registrar: builder.Services.AddSingleton<IAuditoriaService, AuditoriaService>(); en Program.cs

using CuentasApi.Data;
using CuentasApi.Models;

namespace CuentasApi.Services;

public interface IAuditoriaService
{
    void Registrar(string accion);
}

public class AuditoriaService : IAuditoriaService
{
    private readonly AppDbContext _db;

    public AuditoriaService(AppDbContext db)
    {
        _db = db;
    }

    public async void Registrar(string accion)
    {
        _db.Auditorias.Add(new Auditoria { Accion = accion, Fecha = DateTime.UtcNow });
        await _db.SaveChangesAsync();
    }
}
