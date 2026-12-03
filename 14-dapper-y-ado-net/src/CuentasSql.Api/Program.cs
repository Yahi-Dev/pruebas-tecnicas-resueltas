// PARA USAR ESTE ARCHIVO
// Qué hace: arranque de la API (puerto 5140). Registra la fábrica de conexiones, elige el repositorio (ADO.NET o
//           Dapper) según "AccesoDatos" y convierte los errores de negocio en ProblemDetails.
// Dónde va: src/CuentasSql.Api/
// Antes de correrla: crear la base con los scripts de sql/ (ver README).

using System.Text.Json.Serialization;
using CuentasSql.Api.Datos;
using CuentasSql.Api.Errores;

var builder = WebApplication.CreateBuilder(args);

// PASO 1: la cadena de conexión.
// CAMBIA AQUÍ: ConnectionStrings:Banco en appsettings.json.
var cadena = builder.Configuration.GetConnectionString("Banco")
    ?? throw new InvalidOperationException("Falta ConnectionStrings:Banco en appsettings.json.");
builder.Services.AddSingleton(new FabricaConexiones(cadena));

// PASO 2: qué implementación usar.
// CAMBIA AQUÍ: "AccesoDatos": "Ado" o "Dapper" en appsettings.json. El controller no cambia.
if (string.Equals(builder.Configuration["AccesoDatos"], "Ado", StringComparison.OrdinalIgnoreCase))
    builder.Services.AddScoped<ICuentasRepositorio, CuentasRepositorioAdo>();
else
    builder.Services.AddScoped<ICuentasRepositorio, CuentasRepositorioDapper>();

// PASO 3: errores de negocio -> 404/409/422 con ProblemDetails.
builder.Services.AddExceptionHandler<ManejadorErrores>();
builder.Services.AddProblemDetails();

// Los enums viajan como texto ("Ahorro") y no como número.
builder.Services.AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.MapControllers();

app.Run();

// SIN ESTO NO FUNCIONA: los tests de integración usan WebApplicationFactory<Program>.
public partial class Program
{
}
