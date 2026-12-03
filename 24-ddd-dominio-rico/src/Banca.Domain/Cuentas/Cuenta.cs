// PARA USAR ESTE ARCHIVO
// Qué hace: la raíz del agregado Cuenta, con toda la lógica adentro: Depositar, Retirar, Transferir y Bloquear.
//           Desde afuera no se puede tocar el saldo ni la lista de movimientos (private set, IReadOnlyCollection):
//           la única forma de cambiar una cuenta es con sus métodos, y cada uno cumple las invariantes.
// Invariantes (siempre ciertas, pase lo que pase):
//   1. El saldo nunca queda negativo.
//   2. Toda operación es por un monto positivo y en la moneda de la cuenta.
//   3. Una cuenta bloqueada no mueve dinero.
//   4. Cada cambio de saldo deja su movimiento, con el saldo que quedó.
// Dónde va: Domain/Cuentas/
// VA CONECTADO CON: Api/Aplicacion/CuentasService.cs (carga la cuenta, llama a un método y guarda).

using Banca.Domain.Comun;

namespace Banca.Domain.Cuentas;

public sealed class Cuenta : RaizDeAgregado
{
    private readonly List<Movimiento> _movimientos = [];

    // Para EF Core. El código crea cuentas con Abrir(...).
    private Cuenta()
    {
    }

    public int Id { get; private set; }
    public string Numero { get; private set; } = string.Empty;
    public string Titular { get; private set; } = string.Empty;
    public Dinero Saldo { get; private set; } = null!;
    public EstadoCuenta Estado { get; private set; }
    public IReadOnlyCollection<Movimiento> Movimientos => _movimientos;

    public Moneda Moneda => Saldo.Moneda;

    public static Cuenta Abrir(string numero, string titular, Moneda moneda, DateTime fecha)
    {
        if (string.IsNullOrWhiteSpace(titular))
            throw new ExcepcionDeDominio("El titular es obligatorio.");

        var cuenta = new Cuenta
        {
            Numero = numero,
            Titular = titular.Trim(),
            Saldo = Dinero.Cero(moneda),
            Estado = EstadoCuenta.Activa
        };
        cuenta.Registrar(new CuentaAbierta(numero, cuenta.Titular, moneda, fecha));
        return cuenta;
    }

    public void Depositar(Dinero monto, DateTime fecha, string? concepto = null)
    {
        ExigirQuePuedaOperar(monto);
        Acreditar(monto, TipoMovimiento.Deposito, fecha, concepto ?? "Depósito");
        Registrar(new DineroDepositado(Numero, monto, Saldo, fecha));
    }

    public void Retirar(Dinero monto, DateTime fecha, string? concepto = null)
    {
        ExigirQuePuedaOperar(monto);
        ExigirFondos(monto);
        Debitar(monto, TipoMovimiento.Retiro, fecha, concepto ?? "Retiro");
        Registrar(new DineroRetirado(Numero, monto, Saldo, fecha));
    }

    // Cambia dos cuentas. Como viven en la misma base, se guardan con un solo SaveChanges (una transacción).
    public void Transferir(Cuenta destino, Dinero monto, DateTime fecha)
    {
        // PASO 1: las reglas de LAS DOS cuentas antes de cambiar nada. Si una falla, ninguna queda a medias.
        if (destino.Numero == Numero)
            throw new ExcepcionDeDominio("No se puede transferir a la misma cuenta.");
        ExigirQuePuedaOperar(monto);
        destino.ExigirQuePuedaOperar(monto);
        ExigirFondos(monto);

        // PASO 2: mover el dinero.
        Debitar(monto, TipoMovimiento.TransferenciaEnviada, fecha, $"Transferencia a {destino.Numero}");
        destino.Acreditar(monto, TipoMovimiento.TransferenciaRecibida, fecha, $"Transferencia de {Numero}");

        // PASO 3: un solo evento con las dos cuentas.
        Registrar(new TransferenciaRealizada(Numero, destino.Numero, monto, fecha));
    }

    public void Bloquear(string motivo, DateTime fecha)
    {
        if (string.IsNullOrWhiteSpace(motivo))
            throw new ExcepcionDeDominio("El motivo del bloqueo es obligatorio.");

        // Bloquear una cuenta ya bloqueada no es un error, pero tampoco repite el evento.
        if (Estado == EstadoCuenta.Bloqueada)
            return;

        Estado = EstadoCuenta.Bloqueada;
        Registrar(new CuentaBloqueada(Numero, motivo.Trim(), fecha));
    }

    private void ExigirQuePuedaOperar(Dinero monto)
    {
        if (Estado == EstadoCuenta.Bloqueada)
            throw new CuentaBloqueadaException(Numero);
        if (monto.Moneda != Moneda)
            throw new MonedaDistintaException(Moneda, monto.Moneda);
        if (!monto.EsPositivo)
            throw new ExcepcionDeDominio("El monto tiene que ser mayor que cero.");
    }

    private void ExigirFondos(Dinero monto)
    {
        if (Saldo < monto)
            throw new SaldoInsuficienteException(Numero, Saldo, monto);
    }

    private void Acreditar(Dinero monto, TipoMovimiento tipo, DateTime fecha, string concepto)
    {
        Saldo += monto;
        _movimientos.Add(new Movimiento(tipo, monto, Saldo, fecha, concepto));
    }

    private void Debitar(Dinero monto, TipoMovimiento tipo, DateTime fecha, string concepto)
    {
        Saldo -= monto;
        _movimientos.Add(new Movimiento(tipo, monto, Saldo, fecha, concepto));
    }
}
