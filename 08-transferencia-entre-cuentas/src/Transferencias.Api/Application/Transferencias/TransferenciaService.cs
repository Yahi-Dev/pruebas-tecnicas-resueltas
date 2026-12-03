// PARA USAR ESTE ARCHIVO
// Qué hace: transfiere dinero entre dos cuentas en una transacción (todo o nada) con control de concurrencia (RowVersion).
// Dónde va: Application/Transferencias/
// Depende de: AppDbContext, Cuenta, Movimiento, CrearTransferenciaDto, ComprobanteDto, Result.
// Registrar: builder.Services.AddScoped<ITransferenciaService, TransferenciaService>(); en Program.cs

using Microsoft.EntityFrameworkCore;
using Transferencias.Api.Application.Common;
using Transferencias.Api.Domain;
using Transferencias.Api.Infrastructure;

namespace Transferencias.Api.Application.Transferencias;

public class TransferenciaService : ITransferenciaService
{
    private readonly AppDbContext _db;

    public TransferenciaService(AppDbContext db) => _db = db;

    public async Task<Result<ComprobanteDto>> TransferirAsync(CrearTransferenciaDto dto, CancellationToken ct = default)
    {
        // PASO 1: validaciones que no necesitan base de datos (400).
        var error = Validar(dto);
        if (error is not null)
            return Result<ComprobanteDto>.Falla(TipoError.Validacion, error);

        // OJO: con EnableRetryOnFailure (SQL Server, ver Program.cs) la transacción no puede ir suelta. BeginTransactionAsync
        // no falla, pero la primera consulta dentro de ella lanza "The configured execution strategy
        // 'SqlServerRetryingExecutionStrategy' does not support user-initiated transactions".
        // Todo el bloque, transacción incluida, va dentro de CreateExecutionStrategy().ExecuteAsync para reintentarlo completo.
        // En SQLite la estrategia no reintenta: solo ejecuta el bloque una vez.
        var estrategia = _db.Database.CreateExecutionStrategy();
        return await estrategia.ExecuteAsync(() => TransferirEnTransaccionAsync(dto, ct));
    }

    private async Task<Result<ComprobanteDto>> TransferirEnTransaccionAsync(CrearTransferenciaDto dto, CancellationToken ct)
    {
        // OJO: si la estrategia reintenta, descarta lo que quedó cargado del intento anterior y vuelve a leer de la base.
        _db.ChangeTracker.Clear();

        // PASO 2: abrir la transacción. Si se sale sin Commit (return o excepción), el await using hace rollback.
        await using var transaccion = await _db.Database.BeginTransactionAsync(ct);
        try
        {
            // PASO 3: cargar ambas cuentas (404 si alguna no existe).
            var origen = await _db.Cuentas.FirstOrDefaultAsync(c => c.Id == dto.CuentaOrigenId, ct);
            if (origen is null)
                return Result<ComprobanteDto>.Falla(TipoError.NoEncontrado, $"La cuenta origen {dto.CuentaOrigenId} no existe.");

            var destino = await _db.Cuentas.FirstOrDefaultAsync(c => c.Id == dto.CuentaDestinoId, ct);
            if (destino is null)
                return Result<ComprobanteDto>.Falla(TipoError.NoEncontrado, $"La cuenta destino {dto.CuentaDestinoId} no existe.");

            // PASO 4: regla de negocio (422).
            if (origen.Saldo < dto.Monto)
                return Result<ComprobanteDto>.Falla(TipoError.SaldoInsuficiente,
                    $"Saldo insuficiente en la cuenta {origen.Numero}. Disponible: {origen.Saldo:N2}, solicitado: {dto.Monto:N2}.");

            // PASO 5: debitar y acreditar (EF solo marca los cambios; todavía no va nada a la base).
            origen.Saldo -= dto.Monto;
            destino.Saldo += dto.Monto;

            // PASO 6: registrar los 2 movimientos con la misma referencia.
            var referencia = Guid.NewGuid();
            var fecha = DateTime.UtcNow;
            _db.Movimientos.AddRange(
                new Movimiento { CuentaId = origen.Id, Tipo = TipoMovimiento.Debito, Monto = dto.Monto, Fecha = fecha, Referencia = referencia, Descripcion = dto.Descripcion },
                new Movimiento { CuentaId = destino.Id, Tipo = TipoMovimiento.Credito, Monto = dto.Monto, Fecha = fecha, Referencia = referencia, Descripcion = dto.Descripcion });

            // PASO 7: guardar y confirmar. EF manda UPDATE Cuentas ... WHERE Id = @id AND RowVersion = @rowVersionLeido.
            await _db.SaveChangesAsync(ct);
            await transaccion.CommitAsync(ct);

            return Result<ComprobanteDto>.Exito(new ComprobanteDto(
                referencia, origen.Numero, destino.Numero, dto.Monto, dto.Descripcion, fecha, origen.Saldo));
        }
        catch (DbUpdateConcurrencyException)
        {
            // Otra operación cambió una de las cuentas entre nuestra lectura y nuestro UPDATE (RowVersion distinto).
            // OJO: el rollback va sin CancellationToken: aunque el cliente cancele, hay que deshacer.
            await transaccion.RollbackAsync();
            return Result<ComprobanteDto>.Falla(TipoError.Conflicto,
                "Una de las cuentas fue modificada por otra operación. Consulte el saldo e intente de nuevo.");
        }
        catch
        {
            // Cualquier otro error: se deshace débito, crédito y movimientos, y se relanza (el middleware responde 500).
            await transaccion.RollbackAsync();
            throw;
        }
    }

    // CAMBIA AQUÍ: reglas de entrada de tu enunciado (monto máximo, límite diario, etc.).
    private static string? Validar(CrearTransferenciaDto dto)
    {
        if (dto.Monto <= 0)
            return "El monto debe ser mayor que cero.";

        // OJO: la columna es decimal(18,2); SQL Server redondearía 10.555 a 10.56 sin avisar.
        if (decimal.Round(dto.Monto, 2) != dto.Monto)
            return "El monto admite como máximo 2 decimales.";

        if (dto.CuentaOrigenId == dto.CuentaDestinoId)
            return "La cuenta origen y la cuenta destino deben ser distintas.";

        if (dto.Descripcion is { Length: > 200 })
            return "La descripción admite como máximo 200 caracteres.";

        return null;
    }
}
