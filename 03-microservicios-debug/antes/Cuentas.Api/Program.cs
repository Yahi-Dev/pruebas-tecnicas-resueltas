// PARA USAR ESTE ARCHIVO
// Qué hace: arranque del servicio de Cuentas (versión con problemas, para practicar el diagnóstico).
// Dónde va: Cuentas.Api/
// Depende de: Datos/RepositorioCuentas.cs, Mensajeria/*.cs
// Registrar: nada más.

using Cuentas.Api.Datos;
using Cuentas.Api.Mensajeria;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddSingleton<RepositorioCuentas>();

builder.Services.AddHttpClient("notificaciones", cliente =>
{
    cliente.BaseAddress = new Uri("http://localhost:5031");
});

if (builder.Configuration["Cola:Tipo"] == "RabbitMq")
    builder.Services.AddSingleton<IPublicadorMensajes, PublicadorRabbitMq>();
else
    builder.Services.AddSingleton<IPublicadorMensajes, PublicadorHttpEnMemoria>();

var app = builder.Build();

app.UseSwagger();
app.UseSwaggerUI();
app.MapControllers();

app.Run();
