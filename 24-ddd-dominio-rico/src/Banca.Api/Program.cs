// PARA USAR ESTE ARCHIVO
// Qué hace: arma la API: EF Core con SQLite, el despachador de domain events con sus manejadores, el caso de uso,
//           los controllers y los errores como ProblemDetails con traceId.
// Dónde va: Banca.Api/

using System.Diagnostics;
using System.Text.Json.Serialization;
using Banca.Api.Aplicacion;
using Banca.Api.Datos;
using Banca.Api.Errores;
using Banca.Api.Eventos;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// PASO 1: la base. CAMBIA AQUÍ: UseSqlServer(...) con el paquete Microsoft.EntityFrameworkCore.SqlServer.
builder.Services.AddDbContext<BancaDbContext>(opciones =>
    opciones.UseSqlite(builder.Configuration.GetConnectionString("Banca")));

// PASO 2: los domain events. Cada manejador nuevo es una línea más.
// SIN ESTO NO FUNCIONA: BancaDbContext recibe el despachador. Si falta, al arrancar sale "Unable to resolve service
// for type 'Banca.Api.Eventos.DespachadorDeEventos' while attempting to activate 'Banca.Api.Datos.BancaDbContext'."
builder.Services.AddScoped<DespachadorDeEventos>();
builder.Services.AddScoped<IManejadorDeEvento, AlertaTransferenciaGrande>();
builder.Services.AddScoped<IManejadorDeEvento, AvisoDeRetiro>();

// PASO 3: el caso de uso y el reloj (los tests pueden poner uno fijo).
builder.Services.AddScoped<CuentasService>();
builder.Services.AddSingleton(TimeProvider.System);

// PASO 4: lo de HTTP. Los datos los valida el dominio (422); [ApiController] solo rechaza el JSON mal formado (400).
builder.Services.AddControllers(opciones => opciones.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true)
    .AddJsonOptions(opciones => opciones.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddProblemDetails(opciones => opciones.CustomizeProblemDetails = contexto =>
    contexto.ProblemDetails.Extensions.TryAdd("traceId", Activity.Current?.Id ?? contexto.HttpContext.TraceIdentifier));
builder.Services.AddExceptionHandler<ManejadorErrores>();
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

// PASO 5: crea la base y siembra las cuentas de ejemplo (Datos/DatosDeEjemplo.cs).
await app.Services.InicializarBaseDeDatosAsync();

app.Run();

// Para los tests de integración (WebApplicationFactory<Program>).
public partial class Program
{
}
