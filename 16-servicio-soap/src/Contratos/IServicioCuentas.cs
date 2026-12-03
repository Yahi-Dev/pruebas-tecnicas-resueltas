// PARA USAR ESTE ARCHIVO
// Qué hace: contrato SOAP compartido por el servidor (CoreWCF) y el cliente (ChannelFactory): operaciones y faults.
// Dónde va: src/Contratos/ (librería que referencian servidor, cliente y tests).
// Depende de: System.ServiceModel.Primitives 8.1.2 (solo por los atributos) y los DataContract de Mensajes.cs.
// OJO: CoreWCF reconoce los atributos de System.ServiceModel, por eso el MISMO contrato sirve en los dos lados.
//      Si el cliente no tiene esta librería (otra empresa, otro lenguaje), lo arma desde el WSDL con dotnet-svcutil.

using System.ServiceModel;

namespace Contratos;

// CAMBIA AQUÍ: el namespace XML del servicio (Soap.Namespace). Sin él queda "http://tempuri.org/".
[ServiceContract(Namespace = Soap.Namespace)]
public interface IServicioCuentas
{
    // Operación "ConsultarSaldo" (WCF quita el sufijo Async del nombre).
    // SOAPAction: "http://bancoejemplo.com.do/cuentas/v1/IServicioCuentas/ConsultarSaldo"
    [OperationContract]
    [FaultContract(typeof(ErrorServicio))]
    Task<SaldoRespuesta> ConsultarSaldoAsync(string numeroCuenta);

    // SOAPAction: "http://bancoejemplo.com.do/cuentas/v1/IServicioCuentas/RegistrarDeposito"
    [OperationContract]
    [FaultContract(typeof(ErrorServicio))]
    Task<ComprobanteDeposito> RegistrarDepositoAsync(DepositoSolicitud solicitud);
}

public static class Soap
{
    public const string Namespace = "http://bancoejemplo.com.do/cuentas/v1";
}
