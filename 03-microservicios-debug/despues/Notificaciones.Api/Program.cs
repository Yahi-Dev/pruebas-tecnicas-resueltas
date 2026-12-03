// PARA USAR ESTE ARCHIVO
// Qué hace: arranque del servicio de Notificaciones (versión corregida).
// Dónde va: Notificaciones.Api/
// Depende de: Compartido, Mensajeria/*.cs, Controllers/*.cs
// Configurar: appsettings.json -> "Cola" (Memoria o RabbitMq) y "Simulacion" (para reproducir fallas).

using Compartido;
using Notificaciones.Api.Mensajeria;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddHealthChecks();

builder.Services.AddProblemDetails(o => o.CustomizeProblemDetails = c =>
    c.ProblemDetails.Extensions["correlationId"] = c.HttpContext.ObtenerCorrelationId());

builder.Services.AddCorrelacion();
builder.Services.Configure<ColaOptions>(builder.Configuration.GetSection(ColaOptions.Seccion));

// Singleton: guardan estado compartido entre peticiones y el consumidor.
builder.Services.AddSingleton<RegistroNotificaciones>();
builder.Services.AddSingleton<MensajesProcesados>();
builder.Services.AddSingleton<ColaEnMemoria>();
builder.Services.AddScoped<ProcesadorMovimientos>();

if (builder.Configuration["Cola:Tipo"] == "RabbitMq")
    builder.Services.AddHostedService<ConsumidorRabbitMq>();
else
    builder.Services.AddHostedService<ConsumidorEnMemoria>();

var app = builder.Build();

app.UseCorrelacion();
app.UseExceptionHandler();
app.UseStatusCodePages();

app.UseSwagger();
app.UseSwaggerUI();

app.MapControllers();
app.MapHealthChecks("/health");

app.Run();
