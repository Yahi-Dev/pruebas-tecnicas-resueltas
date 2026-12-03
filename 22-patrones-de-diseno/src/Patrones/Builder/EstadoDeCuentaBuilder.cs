// PARA USAR ESTE ARCHIVO
// Qué hace: BUILDER. Arma un estado de cuenta paso a paso (cuenta, período, saldo inicial, movimientos, comisión,
//           mensaje) y en Construir() valida lo obligatorio, ordena, calcula el balance línea por línea y los totales.
// Dónde va: Builder/
// Uso: new EstadoDeCuentaBuilder().ParaCuenta(c).DelPeriodo(desde, hasta).ConSaldoInicial(x).ConMovimiento(...).Construir()

using Patrones.Dominio;

namespace Patrones.Builder;

public sealed record LineaEstadoDeCuenta(DateTime Fecha, string Descripcion, decimal Debito, decimal Credito, decimal Balance);

// El resultado es inmutable: una vez construido, nadie le cambia una línea.
public sealed record EstadoDeCuenta(
    string NumeroCuenta,
    string Titular,
    DateOnly Desde,
    DateOnly Hasta,
    decimal SaldoInicial,
    IReadOnlyList<LineaEstadoDeCuenta> Lineas,
    decimal TotalCreditos,
    decimal TotalDebitos,
    decimal SaldoFinal,
    string? Mensaje);

public class EstadoDeCuentaBuilder
{
    private readonly List<(DateTime Fecha, string Descripcion, decimal Monto)> _movimientos = [];
    private Cuenta? _cuenta;
    private DateOnly? _desde;
    private DateOnly? _hasta;
    private decimal _saldoInicial;
    private decimal _comision;
    private string? _mensaje;

    public EstadoDeCuentaBuilder ParaCuenta(Cuenta cuenta)
    {
        _cuenta = cuenta;
        return this;   // devolver this es lo que permite encadenar las llamadas
    }

    public EstadoDeCuentaBuilder DelPeriodo(DateOnly desde, DateOnly hasta)
    {
        if (hasta < desde)
            throw new ArgumentException("La fecha final del período es anterior a la inicial.", nameof(hasta));
        (_desde, _hasta) = (desde, hasta);
        return this;
    }

    public EstadoDeCuentaBuilder ConSaldoInicial(decimal saldo)
    {
        _saldoInicial = saldo;
        return this;
    }

    // Monto positivo = crédito (entra dinero); negativo = débito (sale).
    public EstadoDeCuentaBuilder ConMovimiento(DateTime fecha, string descripcion, decimal monto)
    {
        _movimientos.Add((fecha, descripcion, monto));
        return this;
    }

    public EstadoDeCuentaBuilder ConComision(decimal comision)
    {
        _comision = comision;
        return this;
    }

    public EstadoDeCuentaBuilder ConMensaje(string mensaje)
    {
        _mensaje = mensaje;
        return this;
    }

    // El Build() del patrón.
    public EstadoDeCuenta Construir()
    {
        // PASO 1: lo obligatorio. El error dice qué faltó y cómo arreglarlo.
        if (_cuenta is null)
            throw new InvalidOperationException("Falta la cuenta: llama a ParaCuenta(...) antes de Construir().");
        if (_desde is not { } desde || _hasta is not { } hasta)
            throw new InvalidOperationException("Falta el período: llama a DelPeriodo(...) antes de Construir().");

        var fuera = _movimientos.FirstOrDefault(m => DateOnly.FromDateTime(m.Fecha) < desde || DateOnly.FromDateTime(m.Fecha) > hasta);
        if (fuera.Descripcion is not null)
            throw new InvalidOperationException($"El movimiento '{fuera.Descripcion}' del {fuera.Fecha:yyyy-MM-dd} está fuera del período.");

        // PASO 2: en orden de fecha (OrderBy es estable: los del mismo día quedan como se agregaron), con el balance
        // corriendo línea por línea.
        var balance = _saldoInicial;
        var lineas = new List<LineaEstadoDeCuenta>();
        foreach (var (fecha, descripcion, monto) in _movimientos.OrderBy(m => m.Fecha))
        {
            balance += monto;
            lineas.Add(new LineaEstadoDeCuenta(fecha, descripcion, monto < 0 ? -monto : 0m, monto > 0 ? monto : 0m, balance));
        }

        // PASO 3: la comisión del mes va al final, el último día del período.
        if (_comision > 0)
        {
            balance -= _comision;
            lineas.Add(new LineaEstadoDeCuenta(hasta.ToDateTime(new TimeOnly(23, 59)), "Comisión por manejo de cuenta", _comision, 0m, balance));
        }

        return new EstadoDeCuenta(_cuenta.Numero, _cuenta.Titular, desde, hasta, _saldoInicial, lineas,
            lineas.Sum(l => l.Credito), lineas.Sum(l => l.Debito), balance, _mensaje);
    }
}
