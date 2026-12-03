// PARA USAR ESTE ARCHIVO
// Qué hace: el "antes" de I. Una interfaz gorda (IServicioCuenta, 10 métodos) obliga a cada canal a implementarla
//           completa aunque use 2 o 4 métodos; el resto lanza NotImplementedException.
// Dónde va: no se copia; es el ejemplo de lo que NO hay que hacer.
// Depende de: nada. Los saldos se simulan con un Dictionary.
// VA CONECTADO CON: Despues.cs de esta misma carpeta (la versión corregida).

namespace Solid.I.Antes;

public interface IServicioCuenta
{
    decimal ConsultarSaldo(string numeroCuenta);
    string GenerarEstadoCuenta(string numeroCuenta);
    void Depositar(string numeroCuenta, decimal monto);
    void Retirar(string numeroCuenta, decimal monto);
    void Transferir(string cuentaOrigen, string cuentaDestino, decimal monto);
    void PagarPrestamo(string numeroCuenta, string numeroPrestamo, decimal monto);
    string AbrirCuenta(string cedulaCliente);
    void SolicitarChequera(string numeroCuenta);
    void BloquearCuenta(string numeroCuenta, string motivo);
    void CerrarCuenta(string numeroCuenta);
}

// El cajero automático solo consulta, deposita y retira... pero está obligado a "implementar" los 10 métodos.
public class CajeroAutomaticoService : IServicioCuenta
{
    private readonly Dictionary<string, decimal> _saldos;

    public CajeroAutomaticoService(Dictionary<string, decimal> saldos) => _saldos = saldos;

    public decimal ConsultarSaldo(string numeroCuenta) => _saldos[numeroCuenta];
    public string GenerarEstadoCuenta(string numeroCuenta) => $"Cuenta {numeroCuenta}: saldo RD$ {_saldos[numeroCuenta]:N2}";
    public void Depositar(string numeroCuenta, decimal monto) => _saldos[numeroCuenta] += monto;

    public void Retirar(string numeroCuenta, decimal monto)
    {
        if (monto > _saldos[numeroCuenta])
            throw new InvalidOperationException($"Fondos insuficientes en la cuenta {numeroCuenta}.");
        _saldos[numeroCuenta] -= monto;
    }

    // OJO: 6 métodos que compilan pero explotan si alguien los llama. El compilador no avisa nada.
    public void Transferir(string cuentaOrigen, string cuentaDestino, decimal monto) => throw new NotImplementedException();
    public void PagarPrestamo(string numeroCuenta, string numeroPrestamo, decimal monto) => throw new NotImplementedException();
    public string AbrirCuenta(string cedulaCliente) => throw new NotImplementedException();
    public void SolicitarChequera(string numeroCuenta) => throw new NotImplementedException();
    public void BloquearCuenta(string numeroCuenta, string motivo) => throw new NotImplementedException();
    public void CerrarCuenta(string numeroCuenta) => throw new NotImplementedException();
}

// La app de consulta solo lee... y carga con 8 métodos que no usa.
public class AppConsultaService : IServicioCuenta
{
    private readonly Dictionary<string, decimal> _saldos;

    public AppConsultaService(Dictionary<string, decimal> saldos) => _saldos = saldos;

    public decimal ConsultarSaldo(string numeroCuenta) => _saldos[numeroCuenta];
    public string GenerarEstadoCuenta(string numeroCuenta) => $"Cuenta {numeroCuenta}: saldo RD$ {_saldos[numeroCuenta]:N2}";

    public void Depositar(string numeroCuenta, decimal monto) => throw new NotImplementedException();
    public void Retirar(string numeroCuenta, decimal monto) => throw new NotImplementedException();
    public void Transferir(string cuentaOrigen, string cuentaDestino, decimal monto) => throw new NotImplementedException();
    public void PagarPrestamo(string numeroCuenta, string numeroPrestamo, decimal monto) => throw new NotImplementedException();
    public string AbrirCuenta(string cedulaCliente) => throw new NotImplementedException();
    public void SolicitarChequera(string numeroCuenta) => throw new NotImplementedException();
    public void BloquearCuenta(string numeroCuenta, string motivo) => throw new NotImplementedException();
    public void CerrarCuenta(string numeroCuenta) => throw new NotImplementedException();
}

// Solo necesita el saldo, pero depende de los 10 métodos: un fake hecho a mano para probarla tendría que
// implementarlos todos, y cualquier cambio en IServicioCuenta (aunque sea en CerrarCuenta) la obliga a recompilar.
public class AlertaSaldoBajoService
{
    private readonly IServicioCuenta _servicio;

    public AlertaSaldoBajoService(IServicioCuenta servicio) => _servicio = servicio;

    public bool TieneSaldoBajo(string numeroCuenta, decimal saldoMinimo) =>
        _servicio.ConsultarSaldo(numeroCuenta) < saldoMinimo;
}
