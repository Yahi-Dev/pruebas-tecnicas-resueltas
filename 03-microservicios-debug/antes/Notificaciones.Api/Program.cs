// PARA USAR ESTE ARCHIVO
// Qué hace: arranque del servicio de Notificaciones (versión con problemas, para practicar el diagnóstico).
// Dónde va: Notificaciones.Api/
// Depende de: Mensajeria/*.cs, Controllers/*.cs
// Registrar: nada más.

using Notificaciones.Api.Mensajeria;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddSingleton<RegistroNotificaciones>();
builder.Services.AddSingleton<ColaEnMemoria>();
builder.Services.AddScoped<ProcesadorMovimientos>();

if (builder.Configuration["Cola:Tipo"] == "RabbitMq")
    builder.Services.AddHostedService<ConsumidorRabbitMq>();
else
    builder.Services.AddHostedService<ConsumidorEnMemoria>();

var app = builder.Build();

app.UseSwagger();
app.UseSwaggerUI();
app.MapControllers();

app.Run();
