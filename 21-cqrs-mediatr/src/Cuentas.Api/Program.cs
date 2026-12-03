// PARA USAR ESTE ARCHIVO
// Qué hace: arranque de la API (puerto 5210): MediatR con dos pipeline behaviors (logging y validación),
//           FluentValidation, errores como ProblemDetails y la base SQLite con datos de ejemplo.
// Dónde va: src/Cuentas.Api/
// Depende de: MediatR 12.5.0, FluentValidation 11.12.0 (+ DependencyInjectionExtensions) y EF Core Sqlite 8.0.34.

using System.Diagnostics;
using System.Globalization;
using System.Text.Json.Serialization;
using Cuentas.Api.Comun;
using Cuentas.Api.Datos;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<AppDbContext>(o => o.UseSqlite(builder.Configuration.GetConnectionString("Cuentas")));

// PASO 1: MediatR. Registra todos los IRequestHandler del proyecto y arma el pipeline.
// OJO: el orden importa. El primer behavior registrado envuelve a los demás: Logging -> Validation -> Handler.
//      Así el log también muestra las peticiones que la validación rechazó.
builder.Services.AddMediatR(cfg =>
{
    cfg.RegisterServicesFromAssemblyContaining<Program>();
    cfg.AddOpenBehavior(typeof(LoggingBehavior<,>));
    cfg.AddOpenBehavior(typeof(ValidationBehavior<,>));
});

// PASO 2: FluentValidation. Registra todos los AbstractValidator<T> del proyecto.
// SIN ESTO NO FUNCIONA: sin esta línea el ValidationBehavior recibe una lista vacía y todo pasa sin validar
// (no da ningún error: simplemente no valida).
builder.Services.AddValidatorsFromAssemblyContaining<Program>();
// Mensajes por defecto en español ("'Titular' no debería estar vacío.").
ValidatorOptions.Global.LanguageManager.Culture = new CultureInfo("es");

// PASO 3: excepciones -> ProblemDetails (400, 404, 422 y 500), todas con traceId para buscarlas en el log.
// OJO: AddProblemDetails() solo no agrega el traceId a lo que escribe ManejadorErrores; [ApiController] sí lo pone.
builder.Services.AddProblemDetails(opciones => opciones.CustomizeProblemDetails = contexto =>
    contexto.ProblemDetails.Extensions.TryAdd("traceId", Activity.Current?.Id ?? contexto.HttpContext.TraceIdentifier));
builder.Services.AddExceptionHandler<ManejadorErrores>();

// OJO: sin SuppressImplicit..., un "titular" que falta o viene null lo rechaza [ApiController] en inglés
//      ("The Titular field is required.") antes de llegar a MediatR. Así todo el formato lo revisa FluentValidation.
builder.Services.AddControllers(o => o.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true)
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

// VA CONECTADO CON: Comun/ManejadorErrores.cs.
app.UseExceptionHandler();

// PASO 4: crear la base SQLite y los datos de ejemplo (en SQL Server: migraciones).
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.EnsureCreatedAsync();
    await AppDbContext.SembrarAsync(db);
}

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
