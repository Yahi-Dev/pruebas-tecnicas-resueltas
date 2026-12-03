// PARA USAR ESTE ARCHIVO
// Qué hace: el "antes" de D. TransferenciaService crea con new sus dependencias concretas (SQL Server y SMTP).
//           No se puede probar sin base de datos ni servidor de correo, y cambiar SMTP por SMS obliga a editar el servicio.
// Dónde va: no se copia; es el ejemplo de lo que NO hay que hacer.
// Depende de: SqlCuentaRepository y SmtpNotificador concretos (simulados con Console para que la demo corra).
// VA CONECTADO CON: Despues.cs de esta misma carpeta (la versión corregida).

namespace Solid.D.Antes;

public class SqlCuentaRepository
{
    // Simula la tabla Cuentas. En la vida real: new SqlConnection(cadenaFija) + SELECT/UPDATE.
    private static readonly Dictionary<string, decimal> Saldos = new()
    {
        ["001-0001"] = 10_000m,
        ["001-0002"] = 2_500m,
    };

    public decimal ObtenerSaldo(string numeroCuenta) => Saldos[numeroCuenta];

    public void ActualizarSaldo(string numeroCuenta, decimal nuevoSaldo)
    {
        Saldos[numeroCuenta] = nuevoSaldo;
        Console.WriteLine($"    [SQL] UPDATE Cuentas SET Saldo = {nuevoSaldo:N2} WHERE Numero = '{numeroCuenta}'");
    }
}

public class SmtpNotificador
{
    public void Enviar(string destino, string mensaje) =>
        Console.WriteLine($"    [SMTP] Para {destino}: {mensaje}");
}

public class TransferenciaService
{
    // OJO: aquí está el problema. La lógica de negocio (alto nivel) depende de detalles concretos (bajo nivel)
    // y los crea ella misma con new: no hay forma de cambiarlos ni de pasarle un mock en un test.
    private readonly SqlCuentaRepository _repositorio = new SqlCuentaRepository();
    private readonly SmtpNotificador _notificador = new SmtpNotificador();

    public void Transferir(string numeroOrigen, string numeroDestino, decimal monto)
    {
        var saldoOrigen = _repositorio.ObtenerSaldo(numeroOrigen);
        if (monto <= 0 || monto > saldoOrigen)
            throw new InvalidOperationException("Monto inválido o fondos insuficientes.");

        _repositorio.ActualizarSaldo(numeroOrigen, saldoOrigen - monto);
        _repositorio.ActualizarSaldo(numeroDestino, _repositorio.ObtenerSaldo(numeroDestino) + monto);

        // Hasta el correo está fijo aquí adentro.
        _notificador.Enviar("cliente@correo.com", $"Transferiste RD$ {monto:N2} a la cuenta {numeroDestino}.");
    }
}
