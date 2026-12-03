// PARA USAR ESTE ARCHIVO
// Qué hace: mensajes del servicio (DataContract): lo que viaja dentro del sobre SOAP y lo que describe el WSDL.
// Dónde va: src/Contratos/
// Depende de: System.Runtime.Serialization (viene con .NET).
// OJO: DataContractSerializer lee los elementos EN ORDEN (Order y luego alfabético). En un sobre escrito a mano,
//      un elemento fuera de orden se ignora y la propiedad queda en su valor por defecto.

using System.Runtime.Serialization;

namespace Contratos;

[DataContract(Namespace = Soap.Namespace)]
public class SaldoRespuesta
{
    [DataMember(Order = 1)]
    public string NumeroCuenta { get; set; } = "";

    [DataMember(Order = 2)]
    public string Titular { get; set; } = "";

    [DataMember(Order = 3)]
    public string Moneda { get; set; } = "";

    [DataMember(Order = 4)]
    public decimal SaldoDisponible { get; set; }

    [DataMember(Order = 5)]
    public DateTime FechaConsultaUtc { get; set; }
}

[DataContract(Namespace = Soap.Namespace)]
public class DepositoSolicitud
{
    // IsRequired = true: si el elemento no viene en el XML, el servidor responde un fault de deserialización.
    [DataMember(Order = 1, IsRequired = true)]
    public string NumeroCuenta { get; set; } = "";

    [DataMember(Order = 2, IsRequired = true)]
    public decimal Monto { get; set; }

    [DataMember(Order = 3)]
    public string? Concepto { get; set; }
}

[DataContract(Namespace = Soap.Namespace)]
public class ComprobanteDeposito
{
    [DataMember(Order = 1)]
    public string NumeroComprobante { get; set; } = "";

    [DataMember(Order = 2)]
    public string NumeroCuenta { get; set; } = "";

    [DataMember(Order = 3)]
    public decimal Monto { get; set; }

    [DataMember(Order = 4)]
    public decimal SaldoNuevo { get; set; }

    [DataMember(Order = 5)]
    public DateTime FechaUtc { get; set; }
}

// Detalle de los FaultException<ErrorServicio>: el cliente lo recibe tipado en ex.Detail.
[DataContract(Namespace = Soap.Namespace)]
public class ErrorServicio
{
    [DataMember(Order = 1)]
    public string Codigo { get; set; } = "";

    [DataMember(Order = 2)]
    public string Mensaje { get; set; } = "";
}

// CAMBIA AQUÍ: los códigos de error de tu servicio. El cliente los compara con ex.Detail.Codigo.
public static class CodigosError
{
    public const string DatosInvalidos = "DATOS_INVALIDOS";
    public const string CuentaNoExiste = "CUENTA_NO_EXISTE";
    public const string MontoInvalido = "MONTO_INVALIDO";
}
