// PARA USAR ESTE ARCHIVO
// Qué hace: cuentas en memoria con datos de ejemplo y el depósito (suma al saldo y arma el comprobante).
// Dónde va: src/ServidorSoap/
// Depende de: Contratos (ComprobanteDeposito).
// Registrar: builder.Services.AddSingleton<RepositorioCuentas>(); en Program.cs (singleton = los datos viven mientras corre).
// CAMBIA AQUÍ: en un caso real esto es EF Core o Dapper; el servicio SOAP no cambia.

using Contratos;

namespace ServidorSoap;

public sealed class Cuenta
{
    public required string Numero { get; init; }
    public required string Titular { get; init; }
    public required string Moneda { get; init; }
    public decimal Saldo { get; set; }
}

public sealed class RepositorioCuentas
{
    // OJO: el servicio atiende varias peticiones a la vez; el lock evita que dos depósitos pisen el mismo saldo.
    private readonly object _bloqueo = new();
    private readonly Dictionary<string, Cuenta> _cuentas = new(StringComparer.OrdinalIgnoreCase);
    private int _ultimoComprobante;

    public RepositorioCuentas()
    {
        // CAMBIA AQUÍ: datos de ejemplo.
        Agregar(new Cuenta { Numero = "1001-0001", Titular = "Ana Pérez", Moneda = "DOP", Saldo = 25_000.00m });
        Agregar(new Cuenta { Numero = "1001-0002", Titular = "Luis Gómez", Moneda = "DOP", Saldo = 1_500.75m });
        Agregar(new Cuenta { Numero = "2002-0001", Titular = "Carmen Díaz", Moneda = "USD", Saldo = 3_200.00m });
    }

    public Cuenta? Buscar(string numeroCuenta)
    {
        lock (_bloqueo)
        {
            // Devuelve una copia para que nadie cambie el saldo por fuera del lock.
            return _cuentas.TryGetValue(numeroCuenta, out var cuenta)
                ? new Cuenta { Numero = cuenta.Numero, Titular = cuenta.Titular, Moneda = cuenta.Moneda, Saldo = cuenta.Saldo }
                : null;
        }
    }

    // null = la cuenta no existe.
    public ComprobanteDeposito? Depositar(string numeroCuenta, decimal monto)
    {
        lock (_bloqueo)
        {
            if (!_cuentas.TryGetValue(numeroCuenta, out var cuenta))
                return null;

            cuenta.Saldo += monto;
            _ultimoComprobante++;

            return new ComprobanteDeposito
            {
                NumeroComprobante = $"DEP-{_ultimoComprobante:D6}",
                NumeroCuenta = cuenta.Numero,
                Monto = monto,
                SaldoNuevo = cuenta.Saldo,
                FechaUtc = DateTime.UtcNow
            };
        }
    }

    private void Agregar(Cuenta cuenta) => _cuentas[cuenta.Numero] = cuenta;
}
