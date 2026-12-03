// PARA USAR ESTE ARCHIVO
// Qué hace: lógica de cuentas: listar con filtros y paginación, obtener por id (con IMemoryCache),
//           crear (sin números duplicados), actualizar y borrar (invalidando la caché).
// Dónde va: Application/Cuentas/
// Depende de: AppDbContext, IMemoryCache, CacheOptions, PaginacionOptions, Result, ErroresCuenta.
// Registrar: builder.Services.AddMemoryCache(); y builder.Services.AddScoped<ICuentaService, CuentaService>(); en Program.cs

using Cuentas.Api.Application.Comun;
using Cuentas.Api.Configuracion;
using Cuentas.Api.Domain;
using Cuentas.Api.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;

namespace Cuentas.Api.Application.Cuentas;

public interface ICuentaService
{
    Task<PaginaResultado<CuentaDto>> ListarAsync(CuentaFiltro filtro, CancellationToken ct = default);
    Task<Result<CuentaDto>> ObtenerPorIdAsync(int id, CancellationToken ct = default);
    Task<Result<CuentaDto>> CrearAsync(CrearCuentaDto dto, CancellationToken ct = default);
    Task<Result> ActualizarAsync(int id, ActualizarCuentaDto dto, CancellationToken ct = default);
    Task<Result> EliminarAsync(int id, CancellationToken ct = default);
}

public sealed class CuentaService(
    AppDbContext db,
    IMemoryCache cache,
    IOptions<CacheOptions> opcionesCache,
    IOptions<PaginacionOptions> opcionesPaginacion,
    ILogger<CuentaService> logger) : ICuentaService
{
    // CAMBIA AQUÍ: el prefijo de la clave si reutilizas el servicio para otra entidad.
    private static string ClaveCache(int id) => $"cuenta:{id}";

    public async Task<PaginaResultado<CuentaDto>> ListarAsync(CuentaFiltro filtro, CancellationToken ct = default)
    {
        // PASO 1: normalizar página y tamaño (nunca más que Paginacion:TamanoMaximo).
        var paginacion = opcionesPaginacion.Value;
        var pagina = Math.Max(filtro.Pagina ?? 1, 1);
        var tamano = filtro.TamanoPagina is > 0
            ? Math.Min(filtro.TamanoPagina.Value, paginacion.TamanoMaximo)
            : paginacion.TamanoPorDefecto;

        // PASO 2: aplicar solo los filtros que llegaron en el query string.
        var consulta = db.Cuentas.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(filtro.Titular))
        {
            // LIKE no distingue mayúsculas en SQLite (ASCII) ni en SQL Server (collation CI por defecto).
            var patron = $"%{filtro.Titular.Trim()}%";
            consulta = consulta.Where(c => EF.Functions.Like(c.Titular, patron));
        }
        if (filtro.Tipo is { } tipo)
            consulta = consulta.Where(c => c.Tipo == tipo);
        if (filtro.Activa is { } activa)
            consulta = consulta.Where(c => c.Activa == activa);

        // PASO 3: contar el total y traer solo la página pedida.
        // OJO: sin OrderBy antes de Skip/Take el orden no está garantizado y las páginas repiten filas.
        var total = await consulta.CountAsync(ct);
        var cuentas = await consulta
            .OrderBy(c => c.Id)
            .Skip((pagina - 1) * tamano)
            .Take(tamano)
            .ToListAsync(ct);

        return PaginaResultado<CuentaDto>.Crear(cuentas.Select(CuentaDto.Desde).ToList(), pagina, tamano, total);
    }

    public async Task<Result<CuentaDto>> ObtenerPorIdAsync(int id, CancellationToken ct = default)
    {
        // PASO 1: buscar primero en la caché.
        if (cache.TryGetValue(ClaveCache(id), out CuentaDto? enCache) && enCache is not null)
        {
            logger.LogDebug("Cuenta {CuentaId} servida desde caché", id);
            return enCache;
        }

        // PASO 2: si no está, ir a la BD.
        var cuenta = await db.Cuentas.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id, ct);
        if (cuenta is null)
            return ErroresCuenta.NoEncontrada(id);

        // PASO 3: guardar en caché con la expiración de appsettings.json (Cache:ExpiracionSegundos).
        var dto = CuentaDto.Desde(cuenta);
        cache.Set(ClaveCache(id), dto, TimeSpan.FromSeconds(opcionesCache.Value.ExpiracionSegundos));
        return dto;
    }

    public async Task<Result<CuentaDto>> CrearAsync(CrearCuentaDto dto, CancellationToken ct = default)
    {
        // PASO 1: regla de negocio: el número de cuenta no se repite (409).
        // OJO: si dos POST llegan a la vez, el índice único de AppDbContext frena el segundo (sale 500 con ProblemDetails).
        if (await db.Cuentas.AnyAsync(c => c.NumeroCuenta == dto.NumeroCuenta, ct))
            return ErroresCuenta.NumeroDuplicado(dto.NumeroCuenta);

        // PASO 2: crear y guardar. El Id lo asigna la BD al hacer SaveChanges.
        var cuenta = Cuenta.Abrir(dto.NumeroCuenta, dto.Titular.Trim(), dto.Tipo, dto.SaldoInicial);
        db.Cuentas.Add(cuenta);
        await db.SaveChangesAsync(ct);

        // OJO: no se escribe el titular en el log (dato personal); basta con el id.
        logger.LogInformation("Cuenta {CuentaId} creada", cuenta.Id);
        return CuentaDto.Desde(cuenta);
    }

    public async Task<Result> ActualizarAsync(int id, ActualizarCuentaDto dto, CancellationToken ct = default)
    {
        var cuenta = await db.Cuentas.FirstOrDefaultAsync(c => c.Id == id, ct);
        if (cuenta is null)
            return ErroresCuenta.NoEncontrada(id);

        // Activa nunca llega null aquí: [Required] en el DTO ya respondió 400 si faltaba.
        cuenta.Actualizar(dto.Titular.Trim(), dto.Tipo, dto.Activa!.Value);
        await db.SaveChangesAsync(ct);

        // SIN ESTO NO FUNCIONA: sin borrar la clave, el GET por id sigue devolviendo los datos viejos hasta que expire.
        cache.Remove(ClaveCache(id));
        logger.LogInformation("Cuenta {CuentaId} actualizada", id);
        return Result.Exito();
    }

    public async Task<Result> EliminarAsync(int id, CancellationToken ct = default)
    {
        // Un solo DELETE en la BD (EF Core 7+), sin cargar la entidad antes.
        var borradas = await db.Cuentas.Where(c => c.Id == id).ExecuteDeleteAsync(ct);
        if (borradas == 0)
            return ErroresCuenta.NoEncontrada(id);

        cache.Remove(ClaveCache(id));
        logger.LogInformation("Cuenta {CuentaId} eliminada", id);
        return Result.Exito();
    }
}
