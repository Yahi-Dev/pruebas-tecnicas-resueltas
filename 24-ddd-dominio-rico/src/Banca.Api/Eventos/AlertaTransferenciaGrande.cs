// PARA USAR ESTE ARCHIVO
// Qué hace: escucha TransferenciaRealizada y deja una alerta en el log si el monto llega al umbral de su moneda.
//           En un banco de verdad sería un caso para cumplimiento, un correo o un mensaje a una cola.
// Por qué un evento y no una línea dentro de Transferir: avisar no es una regla de la cuenta. Cuenta no sabe quién se
//           entera, y se pueden agregar más reacciones sin tocarla.
// Registrar: builder.Services.AddScoped<IManejadorDeEvento, AlertaTransferenciaGrande>(); en Program.cs

using Banca.Domain.Comun;
using Banca.Domain.Cuentas;

namespace Banca.Api.Eventos;

public class AlertaTransferenciaGrande(ILogger<AlertaTransferenciaGrande> logger) : ManejadorDeEvento<TransferenciaRealizada>
{
    // CAMBIA AQUÍ: el umbral de cada moneda.
    private static readonly Dictionary<Moneda, decimal> Umbrales = new()
    {
        [Moneda.DOP] = 500_000m,
        [Moneda.USD] = 10_000m
    };

    public static bool EsGrande(Dinero monto) => monto.Monto >= Umbrales[monto.Moneda];

    protected override Task AtenderAsync(TransferenciaRealizada evento, CancellationToken ct)
    {
        if (EsGrande(evento.Monto))
            logger.LogWarning("Transferencia grande de {Origen} a {Destino} por {Monto}", evento.Origen, evento.Destino, evento.Monto);
        return Task.CompletedTask;
    }
}
