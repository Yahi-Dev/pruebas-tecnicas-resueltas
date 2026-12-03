// PARA USAR ESTE ARCHIVO
// Qué hace: deja en el log las excepciones NO controladas del servicio SOAP. Sin esto CoreWCF responde el fault
//           genérico ("The server was unable to process the request due to an internal error...") y no loguea nada.
// Dónde va: src/ServidorSoap/
// Depende de: CoreWCF (IServiceBehavior, IErrorHandler).
// Registrar: builder.Services.AddSingleton<IServiceBehavior, LogErroresBehavior>(); en Program.cs
//            (CoreWCF aplica a todos los servicios cada IServiceBehavior registrado en DI).

using System.Collections.ObjectModel;
using CoreWCF;
using CoreWCF.Channels;
using CoreWCF.Description;
using CoreWCF.Dispatcher;

namespace ServidorSoap;

public sealed class LogErroresBehavior : IServiceBehavior, IErrorHandler
{
    private readonly ILogger<LogErroresBehavior> _logger;

    public LogErroresBehavior(ILogger<LogErroresBehavior> logger)
    {
        _logger = logger;
    }

    // IErrorHandler: CoreWCF lo llama por cada excepción que sale de una operación.
    public bool HandleError(Exception error)
    {
        // Los FaultException<ErrorServicio> son errores de negocio esperados (ServicioCuentas ya los loguea).
        if (error is not FaultException)
            _logger.LogError(error, "Error no controlado en el servicio SOAP");

        return false; // false = CoreWCF sigue con su manejo normal
    }

    // No cambia la respuesta: el cliente recibe el fault genérico (o el detalle si IncludeExceptionDetailInFaults = true).
    public void ProvideFault(Exception error, MessageVersion version, ref Message fault)
    {
    }

    // IServiceBehavior: se engancha como manejador de errores en cada dispatcher del servicio.
    public void ApplyDispatchBehavior(ServiceDescription serviceDescription, ServiceHostBase serviceHostBase)
    {
        foreach (var dispatcher in serviceHostBase.ChannelDispatchers.OfType<ChannelDispatcher>())
            dispatcher.ErrorHandlers.Add(this);
    }

    public void AddBindingParameters(ServiceDescription serviceDescription, ServiceHostBase serviceHostBase,
        Collection<ServiceEndpoint> endpoints, BindingParameterCollection bindingParameters)
    {
    }

    public void Validate(ServiceDescription serviceDescription, ServiceHostBase serviceHostBase)
    {
    }
}
