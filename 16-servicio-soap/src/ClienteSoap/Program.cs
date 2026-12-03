// PARA USAR ESTE ARCHIVO
// Qué hace: cliente de consola que consume el servicio SOAP con ChannelFactory<IServicioCuentas>: consulta un saldo,
//           registra un depósito y atrapa un fault tipado. Cierra o aborta el canal como se debe.
// Dónde va: src/ClienteSoap/
// Depende de: Contratos (IServicioCuentas y mensajes), System.ServiceModel.Http/.Primitives 8.1.2 y appsettings.json.
// OJO: el servidor tiene que estar corriendo antes (dotnet run --project src/ServidorSoap).

using System.ServiceModel;
using Contratos;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;

// PASO 1: configuración: appsettings.json junto al exe + variables de entorno + argumentos (--ServicioCuentas:Url=...).
var configuracion = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings
{
    Args = args,
    ContentRootPath = AppContext.BaseDirectory
}).Configuration;

var url = configuracion["ServicioCuentas:Url"] ?? "http://localhost:5160/ServicioCuentas.svc";
var timeout = TimeSpan.FromSeconds(configuracion.GetValue("ServicioCuentas:TimeoutSegundos", 15));

// PASO 2: el binding tiene que ser igual al del servidor (BasicHttpBinding = SOAP 1.1 por HTTP).
var binding = new BasicHttpBinding
{
    OpenTimeout = timeout,
    SendTimeout = timeout, // tiempo máximo de cada llamada (enviar y esperar la respuesta)
    ReceiveTimeout = timeout,
    CloseTimeout = timeout,
    // OJO: por defecto son 64 KB; una respuesta más grande falla con "maximum message size quota... exceeded".
    MaxReceivedMessageSize = 1024 * 1024
};

// PASO 3: la fábrica es costosa (créala una vez y reúsala); el canal es liviano (uno por unidad de trabajo).
var fabrica = new ChannelFactory<IServicioCuentas>(binding, new EndpointAddress(url));
var canal = fabrica.CreateChannel();

Console.WriteLine($"Servicio: {url}");
var codigoSalida = 0;
try
{
    // PASO 4: se llama como un método local; WCF arma el sobre SOAP, lo envía y lee la respuesta.
    var saldo = await canal.ConsultarSaldoAsync("1001-0001");
    Console.WriteLine($"Saldo de {saldo.NumeroCuenta} ({saldo.Titular}): {saldo.SaldoDisponible:N2} {saldo.Moneda}");

    var comprobante = await canal.RegistrarDepositoAsync(new DepositoSolicitud
    {
        NumeroCuenta = "1001-0001",
        Monto = 1_500.50m,
        Concepto = "Depósito desde ClienteSoap"
    });
    Console.WriteLine($"Depósito {comprobante.NumeroComprobante} por {comprobante.Monto:N2}. Saldo nuevo: {comprobante.SaldoNuevo:N2}");

    // PASO 5: un error de negocio llega como FaultException<ErrorServicio> con el detalle tipado.
    // Un fault declarado NO daña el canal: se puede seguir usando.
    try
    {
        await canal.ConsultarSaldoAsync("9999-9999");
    }
    catch (FaultException<ErrorServicio> ex) when (ex.Detail.Codigo == CodigosError.CuentaNoExiste)
    {
        Console.WriteLine($"Fault esperado: {ex.Detail.Codigo} - {ex.Detail.Mensaje}");
    }
}
catch (FaultException<ErrorServicio> ex)
{
    Console.WriteLine($"Error del servicio: {ex.Detail.Codigo} - {ex.Detail.Mensaje}");
    codigoSalida = 1;
}
catch (CommunicationException ex)
{
    // Servidor apagado, URL equivocada, fault NO declarado, mensaje más grande que la cuota...
    Console.WriteLine($"No se pudo comunicar con el servicio: {ex.Message}");
    codigoSalida = 2;
}
catch (TimeoutException ex)
{
    Console.WriteLine($"El servicio no respondió a tiempo: {ex.Message}");
    codigoSalida = 3;
}
finally
{
    // PASO 6: cerrar bien el canal y la fábrica. SIN ESTO quedan conexiones abiertas hasta que vence el timeout.
    CerrarOAbortar((ICommunicationObject)canal);
    CerrarOAbortar(fabrica);
}

return codigoSalida;

// OJO: no uses "using" con un canal WCF: Dispose llama a Close() y, si el canal quedó Faulted, Close lanza otra
// excepción que tapa la original. El patrón correcto: Close() si está bien, Abort() si falló.
static void CerrarOAbortar(ICommunicationObject objeto)
{
    try
    {
        if (objeto.State == CommunicationState.Faulted)
            objeto.Abort();
        else
            objeto.Close();
    }
    catch (Exception ex) when (ex is CommunicationException or TimeoutException)
    {
        objeto.Abort();
    }
}
