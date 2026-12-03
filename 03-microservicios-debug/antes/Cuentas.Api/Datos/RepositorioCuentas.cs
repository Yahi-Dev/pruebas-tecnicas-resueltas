// PARA USAR ESTE ARCHIVO
// Qué hace: saldos en memoria (este proyecto trata de comunicación entre servicios, no de base de datos).
// Dónde va: Cuentas.Api/Datos/
// Depende de: nada.
// Registrar: builder.Services.AddSingleton<RepositorioCuentas>(); en Program.cs

namespace Cuentas.Api.Datos;

public class RepositorioCuentas
{
    private readonly Dictionary<string, decimal> _saldos = new()
    {
        ["1001"] = 5000m,
        ["1002"] = 1500m
    };

    private readonly object _candado = new();

    public decimal? ObtenerSaldo(string numero)
    {
        lock (_candado)
            return _saldos.TryGetValue(numero, out var saldo) ? saldo : null;
    }

    public decimal? Depositar(string numero, decimal monto)
    {
        lock (_candado)
        {
            if (!_saldos.ContainsKey(numero))
                return null;

            _saldos[numero] += monto;
            return _saldos[numero];
        }
    }
}
