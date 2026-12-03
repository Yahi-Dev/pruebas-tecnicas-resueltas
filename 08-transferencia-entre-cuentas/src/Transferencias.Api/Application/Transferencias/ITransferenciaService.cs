// Contrato del servicio de transferencias. Registrar: builder.Services.AddScoped<ITransferenciaService, TransferenciaService>();

using Transferencias.Api.Application.Common;

namespace Transferencias.Api.Application.Transferencias;

public interface ITransferenciaService
{
    Task<Result<ComprobanteDto>> TransferirAsync(CrearTransferenciaDto dto, CancellationToken ct = default);
}
