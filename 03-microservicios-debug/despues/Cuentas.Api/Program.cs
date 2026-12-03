// PARA USAR ESTE ARCHIVO
// Qué hace: arranque del servicio de Cuentas (versión corregida).
// Dónde va: Cuentas.Api/
// Depende de: Compartido, Notificaciones/ClienteNotificaciones.cs, Mensajeria/Publicadores.cs
// Configurar: appsettings.json -> "Servicios:Notificaciones" (URL y resiliencia) y "Cola" (Memoria o RabbitMq).

using Compartido;
using Cuentas.Api.Datos;
using Cuentas.Api.Mensajeria;
using Cuentas.Api.Notificaciones;
using Microsoft.Extensions.Options;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddHealthChecks();

// Todo error sale como ProblemDetails con el correlationId: el cliente lo reporta y se busca en los logs.
builder.Services.AddProblemDetails(o => o.CustomizeProblemDetails = c =>
    c.ProblemDetails.Extensions["correlationId"] = c.HttpContext.ObtenerCorrelationId());

builder.Services.AddCorrelacion();
builder.Services.AddSingleton<RepositorioCuentas>();

// PASO 1: cliente HTTP hacia Notificaciones con URL configurable + timeout + reintentos + circuit breaker.
builder.Services.AgregarClienteNotificaciones(builder.Configuration);

// PASO 2: publicador de la cola según configuración.
builder.Services.Configure<ColaOptions>(builder.Configuration.GetSection(ColaOptions.Seccion));

if (builder.Configuration["Cola:Tipo"] == "RabbitMq")
{
    builder.Services.AddSingleton<IPublicadorMensajes, PublicadorRabbitMq>();
}
else
{
    // AddStandardResilienceHandler trae timeout, reintentos y circuit breaker con valores por defecto razonables.
    builder.Services
        .AddHttpClient<IPublicadorMensajes, PublicadorHttpEnMemoria>((sp, http) =>
            http.BaseAddress = new Uri(sp.GetRequiredService<IOptions<NotificacionesOptions>>().Value.UrlBase))
        .AddHttpMessageHandler<CorrelationIdHandler>()
        .AddStandardResilienceHandler();
}

var app = builder.Build();

// OJO: UseCorrelacion va primero para que hasta el log de una excepción no controlada lleve el CorrelationId.
app.UseCorrelacion();
app.UseExceptionHandler();
app.UseStatusCodePages();

app.UseSwagger();
app.UseSwaggerUI();

app.MapControllers();
app.MapHealthChecks("/health");

app.Run();
