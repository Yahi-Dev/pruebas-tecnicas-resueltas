// PARA USAR ESTE ARCHIVO
// Qué hace: transfiere dinero entre dos cuentas: valida el monto, que las cuentas existan y sean distintas, el saldo,
//           el límite diario y, si el monto es alto, consulta la lista de sanciones (servicio HTTP externo).
//           Al final avisa al titular de origen; si el aviso falla, la transferencia queda hecha igual.
// Dónde va: Application/
// Depende de: AppDbContext, TimeProvider, IListaSancionesClient, INotificador, IOptions<ReglasTransferencia>, ILogger.
// Registrar: builder.Services.AddScoped<ITransferenciaService, TransferenciaService>(); en Program.cs
// OJO: cada dependencia está pensada para los tests: el reloj, el correo y el servicio HTTP se cambian por mocks
//      o fakes; el AppDbContext no (en los tests es SQLite en memoria). Ver Unitarios/TransferenciaServiceTests.cs.
// OJO: no controla dos transferencias simultáneas de la misma cuenta; eso está resuelto en 08-transferencia-entre-cuentas.

using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Transferencias.Api.Domain;
using Transferencias.Api.Infrastructure;

namespace Transferencias.Api.Application;

public interface ITransferenciaService
{
    Task<TransferenciaDto> TransferirAsync(CrearTransferenciaDto dto, CancellationToken ct = default);
    Task<TransferenciaDto?> ObtenerAsync(int id, CancellationToken ct = default);
}

public class TransferenciaService(
    AppDbContext db,
    TimeProvider reloj,
    IListaSancionesClient listaSanciones,
    INotificador notificador,
    IOptions<ReglasTransferencia> reglas,
    ILogger<TransferenciaService> logger) : ITransferenciaService
{
    private readonly ReglasTransferencia _reglas = reglas.Value;

    public async Task<TransferenciaDto> TransferirAsync(CrearTransferenciaDto dto, CancellationToken ct = default)
    {
        // PASO 1: validaciones que no necesitan la base de datos.
        if (dto.Monto <= 0)
            throw new ErrorNegocioException(TipoError.Validacion, "MONTO_INVALIDO", "El monto debe ser mayor que cero.");
        if (decimal.Round(dto.Monto, 2) != dto.Monto)
            throw new ErrorNegocioException(TipoError.Validacion, "MONTO_INVALIDO", "El monto no puede tener más de 2 decimales.");
        if (dto.CuentaOrigenId == dto.CuentaDestinoId)
            throw new ErrorNegocioException(TipoError.Validacion, "MISMA_CUENTA", "La cuenta de origen y la de destino deben ser distintas.");

        // PASO 2: las dos cuentas tienen que existir.
        var origen = await db.Cuentas.FindAsync([dto.CuentaOrigenId], ct)
            ?? throw new ErrorNegocioException(TipoError.NoEncontrado, "CUENTA_NO_ENCONTRADA", $"No existe la cuenta de origen {dto.CuentaOrigenId}.");
        var destino = await db.Cuentas.FindAsync([dto.CuentaDestinoId], ct)
            ?? throw new ErrorNegocioException(TipoError.NoEncontrado, "CUENTA_NO_ENCONTRADA", $"No existe la cuenta de destino {dto.CuentaDestinoId}.");

        // PASO 3: saldo suficiente.
        if (origen.Saldo < dto.Monto)
            throw new ErrorNegocioException(TipoError.ReglaDeNegocio, "SALDO_INSUFICIENTE",
                $"Saldo insuficiente: disponible {Formato(origen.Saldo)}, solicitado {Formato(dto.Monto)}.");

        // PASO 4: límite diario. "Hoy" sale del TimeProvider (nunca DateTime.UtcNow): así un test puede poner
        //         las 23:55 y avanzar al día siguiente sin esperar.
        var ahora = reloj.GetUtcNow().UtcDateTime;
        var inicioDelDia = ahora.Date;
        var montosDeHoy = await db.Transferencias
            .Where(t => t.CuentaOrigenId == origen.Id && t.FechaUtc >= inicioDelDia && t.FechaUtc < inicioDelDia.AddDays(1))
            .Select(t => t.Monto)
            .ToListAsync(ct);
        // OJO: se suma en memoria porque SQLite no suma decimal en SQL ("SQLite cannot apply aggregate operator 'Sum'
        //      on expressions of type 'decimal'"). Con SQL Server usa SumAsync(t => t.Monto).
        var transferidoHoy = montosDeHoy.Sum();
        if (transferidoHoy + dto.Monto > _reglas.LimiteDiario)
            throw new ErrorNegocioException(TipoError.ReglaDeNegocio, "LIMITE_DIARIO",
                $"Se supera el límite diario de {Formato(_reglas.LimiteDiario)}: hoy ya se transfirió {Formato(transferidoHoy)}.");

        // PASO 5: los montos altos se consultan en la lista de sanciones (servicio HTTP externo).
        if (dto.Monto >= _reglas.MontoConsultaSanciones)
            await ValidarListaDeSancionesAsync(destino, ct);

        // PASO 6: mover el dinero. Un solo SaveChanges = una sola transacción (se guarda todo o nada).
        origen.Debitar(dto.Monto);
        destino.Acreditar(dto.Monto);
        var transferencia = new Transferencia
        {
            CuentaOrigenId = origen.Id,
            CuentaDestinoId = destino.Id,
            Monto = dto.Monto,
            Concepto = dto.Concepto.Trim(),
            FechaUtc = ahora
        };
        db.Transferencias.Add(transferencia);
        await db.SaveChangesAsync(ct);

        // PASO 7: avisar al titular. Si el correo falla se registra y la transferencia NO se deshace.
        try
        {
            await notificador.EnviarAsync(new Notificacion(
                origen.Email,
                "Transferencia realizada",
                $"Transferiste {Formato(dto.Monto)} a la cuenta {destino.NumeroCuenta}. Saldo disponible: {Formato(origen.Saldo)}."), ct);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "No se pudo notificar la transferencia {TransferenciaId}", transferencia.Id);
        }

        return ADto(transferencia);
    }

    public async Task<TransferenciaDto?> ObtenerAsync(int id, CancellationToken ct = default)
    {
        var transferencia = await db.Transferencias.AsNoTracking().FirstOrDefaultAsync(t => t.Id == id, ct);
        return transferencia is null ? null : ADto(transferencia);
    }

    private async Task ValidarListaDeSancionesAsync(Cuenta destino, CancellationToken ct)
    {
        bool enLista;
        try
        {
            enLista = await listaSanciones.EstaEnListaAsync(destino.Titular, ct);
        }
        catch (Exception ex) when (ex is HttpRequestException || (ex is TaskCanceledException && !ct.IsCancellationRequested))
        {
            // Caído o más lento que el Timeout del HttpClient: no se transfiere a ciegas.
            throw new ErrorNegocioException(TipoError.ServicioNoDisponible, "LISTA_SANCIONES_NO_DISPONIBLE",
                "No se pudo consultar la lista de sanciones. Intenta más tarde.", ex);
        }

        if (enLista)
            throw new ErrorNegocioException(TipoError.ReglaDeNegocio, "DESTINO_EN_REVISION",
                $"La cuenta destino {destino.NumeroCuenta} está en revisión; la transferencia no se hizo.");
    }

    private static TransferenciaDto ADto(Transferencia t) =>
        new(t.Id, t.CuentaOrigenId, t.CuentaDestinoId, t.Monto, t.Concepto, t.FechaUtc);

    // Montos con formato fijo (1,500.00) sin importar la cultura del servidor.
    private static string Formato(decimal monto) => monto.ToString("N2", CultureInfo.InvariantCulture);
}
