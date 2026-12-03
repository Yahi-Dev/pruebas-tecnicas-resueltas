// PARA USAR ESTE ARCHIVO
// Qué hace: implementación del servicio SOAP: valida, consulta o deposita y devuelve los errores de negocio
//           como FaultException<ErrorServicio> (declarados en el contrato con [FaultContract]).
// Dónde va: src/ServidorSoap/
// Depende de: Contratos (IServicioCuentas y mensajes), RepositorioCuentas y CoreWCF.
// Registrar: builder.Services.AddTransient<ServicioCuentas>(); y en UseServiceModel:
//            AddService<ServicioCuentas>() + AddServiceEndpoint<ServicioCuentas, IServicioCuentas>(...) (Program.cs).
// OJO: aquí se usa CoreWCF.FaultException (lado servidor); el cliente atrapa System.ServiceModel.FaultException.
//      No mezcles "using CoreWCF;" y "using System.ServiceModel;" en el mismo archivo: los nombres chocan.

using Contratos;
using CoreWCF;

namespace ServidorSoap;

// Mismo namespace que el contrato y el binding: el WSDL sale en un solo documento (sin wsdl:import a tempuri.org),
// que algunos clientes viejos (Java, PHP, SoapUI antiguos) leen mejor.
[ServiceBehavior(Namespace = Soap.Namespace)]
public class ServicioCuentas : IServicioCuentas
{
    private readonly RepositorioCuentas _repositorio;
    private readonly ILogger<ServicioCuentas> _logger;

    // CoreWCF crea el servicio con la DI de ASP.NET Core (por eso puede recibir dependencias en el constructor).
    public ServicioCuentas(RepositorioCuentas repositorio, ILogger<ServicioCuentas> logger)
    {
        _repositorio = repositorio;
        _logger = logger;
    }

    public Task<SaldoRespuesta> ConsultarSaldoAsync(string numeroCuenta)
    {
        // PASO 1: validar la entrada.
        if (string.IsNullOrWhiteSpace(numeroCuenta))
            throw Falla(CodigosError.DatosInvalidos, "El número de cuenta es obligatorio.");

        // PASO 2: buscar; si no existe, fault de negocio (no una excepción genérica).
        var cuenta = _repositorio.Buscar(numeroCuenta.Trim())
            ?? throw Falla(CodigosError.CuentaNoExiste, $"La cuenta {numeroCuenta} no existe.");

        // PASO 3: armar la respuesta (DataContract).
        return Task.FromResult(new SaldoRespuesta
        {
            NumeroCuenta = cuenta.Numero,
            Titular = cuenta.Titular,
            Moneda = cuenta.Moneda,
            SaldoDisponible = cuenta.Saldo,
            FechaConsultaUtc = DateTime.UtcNow
        });
    }

    public Task<ComprobanteDeposito> RegistrarDepositoAsync(DepositoSolicitud solicitud)
    {
        // PASO 1: validar la entrada. CAMBIA AQUÍ: tus reglas (monto máximo, cuenta activa, horario...).
        if (solicitud is null || string.IsNullOrWhiteSpace(solicitud.NumeroCuenta))
            throw Falla(CodigosError.DatosInvalidos, "El número de cuenta es obligatorio.");

        if (solicitud.Monto <= 0 || decimal.Round(solicitud.Monto, 2) != solicitud.Monto)
            throw Falla(CodigosError.MontoInvalido, "El monto debe ser mayor que cero y con máximo 2 decimales.");

        // PASO 2: depositar (el repositorio suma con lock y arma el comprobante).
        var comprobante = _repositorio.Depositar(solicitud.NumeroCuenta.Trim(), solicitud.Monto)
            ?? throw Falla(CodigosError.CuentaNoExiste, $"La cuenta {solicitud.NumeroCuenta} no existe.");

        _logger.LogInformation("Depósito {Comprobante} de {Monto} en la cuenta {Cuenta}",
            comprobante.NumeroComprobante, comprobante.Monto, comprobante.NumeroCuenta);
        return Task.FromResult(comprobante);
    }

    // FaultException<T> = error ESPERADO y declarado en el WSDL: el cliente lo recibe tipado en ex.Detail.
    // OJO: una excepción normal (InvalidOperationException...) llega como un fault genérico sin detalle.
    private FaultException<ErrorServicio> Falla(string codigo, string mensaje)
    {
        _logger.LogWarning("Fault {Codigo}: {Mensaje}", codigo, mensaje);
        return new FaultException<ErrorServicio>(new ErrorServicio { Codigo = codigo, Mensaje = mensaje }, new FaultReason(mensaje));
    }
}
