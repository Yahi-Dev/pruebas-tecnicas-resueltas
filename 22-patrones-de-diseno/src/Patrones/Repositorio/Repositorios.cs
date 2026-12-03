// PARA USAR ESTE ARCHIVO
// Qué hace: REPOSITORY + UNIT OF WORK. Los repositorios esconden las consultas de EF Core detrás de métodos con
//           nombres del negocio. La unidad de trabajo junta los cambios hechos con varios repositorios y los guarda
//           todos de una vez: un solo SaveChanges = una sola transacción en la base (todo o nada).
// Dónde va: Repositorio/ (en una API: las interfaces en Application/, las clases en Infrastructure/)
// Registrar: AddScoped para los tres (ver Registro.cs).
// SIN ESTO NO FUNCIONA: los tres tienen que ser Scoped, igual que el AppDbContext. Así comparten EL MISMO DbContext
//                       de la petición y el SaveChanges de la unidad de trabajo guarda lo que tocaron los repositorios.
// VA CONECTADO CON: Servicios/TransferenciaService.cs (lo usa) y Decorator/CuentaRepositoryConLog.cs (lo envuelve).

using Microsoft.EntityFrameworkCore;
using Patrones.Datos;
using Patrones.Dominio;
using Patrones.Specification;

namespace Patrones.Repositorio;

// OJO: nada de IRepository<T> genérico con GetAll/Add/Update/Delete encima de EF Core: eso es repetir el DbSet.
//      El repositorio vale la pena cuando sus métodos hablan del negocio.
public interface ICuentaRepository
{
    Task<Cuenta?> ObtenerPorIdAsync(int id, CancellationToken ct = default);

    Task<Cuenta?> ObtenerPorNumeroAsync(string numero, CancellationToken ct = default);

    Task<IReadOnlyList<Cuenta>> ListarAsync(Specification<Cuenta> especificacion, CancellationToken ct = default);
}

public interface ITransaccionRepository
{
    void Agregar(Transaccion transaccion);
}

public interface IUnitOfWork
{
    ICuentaRepository Cuentas { get; }

    ITransaccionRepository Transacciones { get; }

    Task<int> GuardarCambiosAsync(CancellationToken ct = default);
}

public class CuentaRepository(AppDbContext db) : ICuentaRepository
{
    public Task<Cuenta?> ObtenerPorIdAsync(int id, CancellationToken ct = default) =>
        db.Cuentas.FirstOrDefaultAsync(c => c.Id == id, ct);

    public Task<Cuenta?> ObtenerPorNumeroAsync(string numero, CancellationToken ct = default) =>
        db.Cuentas.FirstOrDefaultAsync(c => c.Numero == numero, ct);

    public async Task<IReadOnlyList<Cuenta>> ListarAsync(Specification<Cuenta> especificacion, CancellationToken ct = default) =>
        await db.Cuentas.Where(especificacion.Criterio).OrderBy(c => c.Numero).ToListAsync(ct);
}

public class TransaccionRepository(AppDbContext db) : ITransaccionRepository
{
    // Solo agrega al DbContext. Se guarda cuando la unidad de trabajo llame a GuardarCambiosAsync.
    public void Agregar(Transaccion transaccion) => db.Transacciones.Add(transaccion);
}

public class UnitOfWork(AppDbContext db, ICuentaRepository cuentas, ITransaccionRepository transacciones) : IUnitOfWork
{
    public ICuentaRepository Cuentas => cuentas;

    public ITransaccionRepository Transacciones => transacciones;

    public Task<int> GuardarCambiosAsync(CancellationToken ct = default) => db.SaveChangesAsync(ct);
}
