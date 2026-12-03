// PARA USAR ESTE ARCHIVO
// Qué hace: hospeda el servicio SOAP con CoreWCF dentro de ASP.NET Core (puerto 5160): BasicHttpBinding en
//           /ServicioCuentas.svc y el WSDL en /ServicioCuentas.svc?wsdl.
// Dónde va: src/ServidorSoap/
// Depende de: CoreWCF.Http y CoreWCF.Primitives 1.9.2, Contratos, ServicioCuentas y RepositorioCuentas.
// OJO: no usa top-level statements para que los tests levanten el servidor de verdad con Program.CrearApp(...).

using Contratos;
using CoreWCF;
using CoreWCF.Configuration;
using CoreWCF.Description;

namespace ServidorSoap;

public class Program
{
    // CAMBIA AQUÍ: la ruta del servicio. El WSDL queda en la misma ruta + "?wsdl".
    public const string RutaServicio = "/ServicioCuentas.svc";

    public static void Main(string[] args) => CrearApp(args).Run();

    public static WebApplication CrearApp(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);

        // PASO 1: CoreWCF y el WSDL.
        // SIN ESTO NO FUNCIONA: sin AddServiceModelServices, UseServiceModel falla al arrancar.
        builder.Services.AddServiceModelServices();
        builder.Services.AddServiceModelMetadata();
        // El WSDL usa el host y el puerto con que se pidió (sirve detrás de un proxy y con el puerto libre de los tests).
        builder.Services.AddSingleton<IServiceBehavior, UseRequestHeadersForMetadataAddressBehavior>();
        // OJO: sin esto, una excepción no controlada del servicio no deja nada en el log (VA CONECTADO CON: LogErroresBehavior.cs).
        builder.Services.AddSingleton<IServiceBehavior, LogErroresBehavior>();

        // PASO 2: dependencias del servicio.
        builder.Services.AddSingleton<RepositorioCuentas>();
        builder.Services.AddTransient<ServicioCuentas>();

        var app = builder.Build();

        // PASO 3: endpoint SOAP 1.1 con BasicHttpBinding (el más compatible: .NET Framework, Java, SoapUI, PHP...).
        app.UseServiceModel(servicios =>
        {
            servicios.AddService<ServicioCuentas>(opciones =>
                // OJO: true solo en desarrollo; manda al cliente el detalle de los errores NO controlados.
                opciones.DebugBehavior.IncludeExceptionDetailInFaults = app.Environment.IsDevelopment());

            // CAMBIA AQUÍ: para HTTPS usa new BasicHttpBinding(BasicHttpSecurityMode.Transport).
            var binding = new BasicHttpBinding { Namespace = Soap.Namespace };
            servicios.AddServiceEndpoint<ServicioCuentas, IServicioCuentas>(binding, RutaServicio);

            // PASO 4: publicar el WSDL por GET.
            var metadatos = app.Services.GetRequiredService<ServiceMetadataBehavior>();
            metadatos.HttpGetEnabled = true;
        });

        app.MapGet("/", () => Results.Text($"Servicio SOAP de cuentas. WSDL: {RutaServicio}?wsdl"));
        return app;
    }
}
