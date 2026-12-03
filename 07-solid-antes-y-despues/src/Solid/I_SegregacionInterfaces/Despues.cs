// PARA USAR ESTE ARCHIVO
// Qué hace: el "después" de I. La interfaz gorda se parte en interfaces pequeñas por rol (consulta, caja, pagos,
//           administración). Cada canal implementa solo lo que hace y cada cliente depende solo de lo que usa.
// Dónde va: interfaces en Application/Cuentas/; implementaciones en Application/ o Infrastructure/.
// Depende de: nada. Los saldos se simulan con un Dictionary.
// Registrar: builder.Services.AddScoped<IConsultaCuenta, AppConsultaService>();
//            builder.Services.AddScoped<AlertaSaldoBajoService>();
//            (primero cambia el Dictionary del constructor por tu repositorio; el Dictionary no está registrado en DI)

namespace Solid.I.Despues;

// Entre las 4 interfaces están los mismos 10 métodos de antes, agrupados por quién los usa.
public interface IConsultaCuenta
{
    decimal ConsultarSaldo(string numeroCuenta);
    string GenerarEstadoCuenta(string numeroCuenta);
}

public interface IOperacionesCaja
{
    void Depositar(string numeroCuenta, decimal monto);
    void Retirar(string numeroCuenta, decimal monto);
}

// Estas dos las implementarían la banca en línea y la sucursal (no se muestran para no alargar el ejemplo).
// Una clase puede implementar varias: class SucursalService : IConsultaCuenta, IOperacionesCaja, IPagos, IAdministracionCuenta
public interface IPagos
{
    void Transferir(string cuentaOrigen, string cuentaDestino, decimal monto);
    void PagarPrestamo(string numeroCuenta, string numeroPrestamo, decimal monto);
}

public interface IAdministracionCuenta
{
    string AbrirCuenta(string cedulaCliente);
    void SolicitarChequera(string numeroCuenta);
    void BloquearCuenta(string numeroCuenta, string motivo);
    void CerrarCuenta(string numeroCuenta);
}

// El cajero implementa solo los 2 roles que usa: cero NotImplementedException.
// OJO al registrarlo en DI por sus dos interfaces: AddScoped<IConsultaCuenta, CajeroAutomaticoService>() y
// AddScoped<IOperacionesCaja, CajeroAutomaticoService>() crean DOS instancias distintas. Para compartir una:
// builder.Services.AddScoped<CajeroAutomaticoService>();
// builder.Services.AddScoped<IConsultaCuenta>(sp => sp.GetRequiredService<CajeroAutomaticoService>());
// builder.Services.AddScoped<IOperacionesCaja>(sp => sp.GetRequiredService<CajeroAutomaticoService>());
public class CajeroAutomaticoService : IConsultaCuenta, IOperacionesCaja
{
    private readonly Dictionary<string, decimal> _saldos;

    // CAMBIA AQUÍ: en un proyecto real recibe el repositorio o AppDbContext en vez del Dictionary.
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
}

// La app de consulta implementa solo consulta. Llamar app.Retirar(...) ya ni compila.
public class AppConsultaService : IConsultaCuenta
{
    private readonly Dictionary<string, decimal> _saldos;

    public AppConsultaService(Dictionary<string, decimal> saldos) => _saldos = saldos;

    public decimal ConsultarSaldo(string numeroCuenta) => _saldos[numeroCuenta];
    public string GenerarEstadoCuenta(string numeroCuenta) => $"Cuenta {numeroCuenta}: saldo RD$ {_saldos[numeroCuenta]:N2}";
}

// Solo necesita consultar: depende de 2 métodos, no de 10. En el test se simula IConsultaCuenta y listo.
public class AlertaSaldoBajoService
{
    private readonly IConsultaCuenta _consulta;

    public AlertaSaldoBajoService(IConsultaCuenta consulta) => _consulta = consulta;

    public bool TieneSaldoBajo(string numeroCuenta, decimal saldoMinimo) =>
        _consulta.ConsultarSaldo(numeroCuenta) < saldoMinimo;
}
