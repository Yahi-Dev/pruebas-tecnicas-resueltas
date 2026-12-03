// Options de la sección "ReglasTransferencia" de appsettings.json.
// Registrar: builder.Services.Configure<ReglasTransferencia>(builder.Configuration.GetSection(ReglasTransferencia.Seccion));
// OJO: en los tests unitarios IOptions no se mockea: Options.Create(new ReglasTransferencia { ... }).

namespace Transferencias.Api.Application;

public class ReglasTransferencia
{
    public const string Seccion = "ReglasTransferencia";

    // Suma máxima que una cuenta puede transferir en un día (UTC).
    public decimal LimiteDiario { get; set; } = 50_000m;

    // Desde este monto (incluido) se consulta la lista de sanciones antes de transferir.
    public decimal MontoConsultaSanciones { get; set; } = 10_000m;
}
