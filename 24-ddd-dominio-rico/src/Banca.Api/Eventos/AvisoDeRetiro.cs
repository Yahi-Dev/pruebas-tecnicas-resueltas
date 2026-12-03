using Banca.Domain.Cuentas;

namespace Banca.Api.Eventos;

// Escucha DineroRetirado y avisa al cliente. CAMBIA AQUÍ: un correo o un SMS de verdad en vez del log.
public class AvisoDeRetiro(ILogger<AvisoDeRetiro> logger) : ManejadorDeEvento<DineroRetirado>
{
    protected override Task AtenderAsync(DineroRetirado evento, CancellationToken ct)
    {
        logger.LogInformation("Aviso a la cuenta {Numero}: retiro de {Monto}. Saldo disponible: {Saldo}",
            evento.Numero, evento.Monto, evento.SaldoNuevo);
        return Task.CompletedTask;
    }
}
