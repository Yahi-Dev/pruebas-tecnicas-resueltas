// PARA USAR ESTE ARCHIVO
// Qué hace: cobra la comisión mensual de manejo. Usa SPECIFICATION (a qué cuentas), FACTORY + STRATEGY (cuánto le
//           toca a cada una) y UNIT OF WORK (se guardan todas juntas).
// Dónde va: Servicios/ (en una API, Application/)
// Registrar: services.AddScoped<ComisionService>();
// OJO: si se corre dos veces en el mes, cobra dos veces. Un proceso de verdad lleva una tabla con índice único por
//      cuenta y mes, como los intereses del proyecto 20.

using Patrones.Dominio;
using Patrones.Factory;
using Patrones.Repositorio;
using Patrones.Specification;

namespace Patrones.Servicios;

public sealed record ComisionCobrada(string Numero, TipoCuenta Tipo, decimal Monto, decimal SaldoNuevo);

public class ComisionService(IUnitOfWork unidad, ComisionFactory comisiones)
{
    public async Task<IReadOnlyList<ComisionCobrada>> CobrarComisionesDelMesAsync(CancellationToken ct = default)
    {
        // PASO 1: SPECIFICATION. Solo las cuentas activas.
        var cuentas = await unidad.Cuentas.ListarAsync(new CuentaActivaSpec(), ct);

        // PASO 2: FACTORY + STRATEGY. Cada cuenta con la regla de su tipo.
        var cobradas = new List<ComisionCobrada>();
        foreach (var cuenta in cuentas)
        {
            // Nunca más de lo que hay: una comisión no deja la cuenta en negativo.
            var comision = Math.Min(comisiones.CalcularComision(cuenta), cuenta.Saldo);
            if (comision <= 0)
                continue;

            cuenta.Saldo -= comision;
            cobradas.Add(new ComisionCobrada(cuenta.Numero, cuenta.Tipo, comision, cuenta.Saldo));
        }

        // PASO 3: UNIT OF WORK. Un solo guardado para todas: se cobran todas o ninguna.
        await unidad.GuardarCambiosAsync(ct);
        return cobradas;
    }
}
