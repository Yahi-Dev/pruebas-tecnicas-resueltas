// PARA USAR ESTE ARCHIVO
// Qué hace: el punto de entrada y la "composition root": el único lugar que conoce todas las capas y las une.
// Dónde va: Cuentas.Api/
// Por qué aquí: Api referencia a Infrastructure SOLO para registrarla. Los controllers usan Application.

using System.Diagnostics;
using System.Text.Json.Serialization;
using Cuentas.Api.Errores;
using Cuentas.Application;
using Cuentas.Infrastructure;
using Cuentas.Infrastructure.Datos;

var builder = WebApplication.CreateBuilder(args);

// PASO 1: las capas. Cada una registra lo suyo con su método AddX.
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

// PASO 2: lo de HTTP: controllers con enums como texto, errores como ProblemDetails (con traceId) y Swagger.
// OJO: sin SuppressImplicit..., un "titular" que falta o viene null lo rechaza [ApiController] en inglés
//      ("The Titular field is required.") antes de llegar al validador. Así todo el formato lo revisa FluentValidation.
builder.Services.AddControllers(opciones => opciones.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true)
    .AddJsonOptions(opciones => opciones.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddProblemDetails(opciones => opciones.CustomizeProblemDetails = contexto =>
    contexto.ProblemDetails.Extensions.TryAdd("traceId", Activity.Current?.Id ?? contexto.HttpContext.TraceIdentifier));
builder.Services.AddExceptionHandler<ManejadorErrores>();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

// SIN ESTO NO FUNCIONA: sin UseExceptionHandler, ManejadorErrores no corre y un 422 sale como 500.
app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.MapControllers();

// PASO 3: migraciones y datos de ejemplo (Infrastructure/Datos/InicializadorBaseDeDatos.cs).
await app.Services.InicializarBaseDeDatosAsync();

app.Run();

// Para los tests de integración (WebApplicationFactory<Program>).
public partial class Program
{
}
