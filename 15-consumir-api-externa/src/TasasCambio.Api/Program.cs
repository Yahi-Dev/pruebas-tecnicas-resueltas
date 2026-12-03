// PARA USAR ESTE ARCHIVO
// Qué hace: arranque de la API de tasas de cambio (puerto 5150): cliente HTTP con resiliencia y caché, controllers,
//           Swagger y errores como ProblemDetails.
// Dónde va: src/TasasCambio.Api/
// Depende de: ApiExterna/RegistroTasasCambio.cs y Errores/ApiExternaExceptionHandler.cs.
// OJO: por defecto llama a la API falsa (src/ApiTasasFalsa, puerto 5151): levántala primero o pon
//      "TasasApi:UsarApiFalsa": false en appsettings.json para usar la real.

using TasasCambio.Api.ApiExterna;
using TasasCambio.Api.Errores;

var builder = WebApplication.CreateBuilder(args);

// PASO 1: Options validadas + cliente tipado + Polly + caché + servicio (todo en una línea).
builder.Services.AddTasasDeCambio(builder.Configuration);

// PASO 2: controllers y Swagger.
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c => c.SwaggerDoc("v1", new() { Title = "Tasas de cambio API", Version = "v1" }));

// PASO 3: errores como ProblemDetails. ApiExternaException -> 502/503/504; lo demás -> 500.
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ApiExternaExceptionHandler>();

var app = builder.Build();

// PASO 4: pipeline. SIN ESTO NO FUNCIONA: sin UseExceptionHandler la excepción sale como 500 sin cuerpo.
app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(); // http://localhost:5150/swagger
}

app.MapControllers();

app.Run();

// SIN ESTO NO FUNCIONA: los tests de integración usan WebApplicationFactory<Program>.
public partial class Program
{
}
