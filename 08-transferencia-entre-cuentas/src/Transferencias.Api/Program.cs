// PARA USAR ESTE ARCHIVO
// Qué hace: arma la API: base de datos (switch Sqlite/SqlServer), servicios, controllers, Swagger y datos semilla.
// Dónde va: raíz del proyecto API.
// Depende de: AppDbContext, ITransferenciaService/TransferenciaService y appsettings.json (ProveedorBd y ConnectionStrings).

using Microsoft.EntityFrameworkCore;
using Transferencias.Api.Application.Transferencias;
using Transferencias.Api.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

// PASO 1: base de datos según "ProveedorBd" en appsettings.json.
// CAMBIA AQUÍ: "Sqlite" (por defecto, no instala nada) o "SqlServer" (LocalDB, rowversion nativo).
var proveedor = builder.Configuration["ProveedorBd"] ?? "Sqlite";
builder.Services.AddDbContext<AppDbContext>(opciones =>
{
    if (proveedor.Equals("SqlServer", StringComparison.OrdinalIgnoreCase))
    {
        // OJO: EnableRetryOnFailure reintenta errores transitorios, pero obliga a envolver la transacción
        // explícita en CreateExecutionStrategy().ExecuteAsync (ver TransferenciaService).
        opciones.UseSqlServer(builder.Configuration.GetConnectionString("SqlServer"),
            sql => sql.EnableRetryOnFailure());
    }
    else
    {
        opciones.UseSqlite(builder.Configuration.GetConnectionString("Sqlite"));
    }
});

// PASO 2: servicios de la aplicación.
// SIN ESTO NO FUNCIONA: si falta, sale "Unable to resolve service for type
// 'Transferencias.Api.Application.Transferencias.ITransferenciaService' while attempting to activate 'TransferenciasController'".
builder.Services.AddScoped<ITransferenciaService, TransferenciaService>();

// PASO 3: controllers, Swagger y ProblemDetails para los errores.
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddProblemDetails();

var app = builder.Build();

// PASO 4: crear la base con los datos semilla si no existe.
// OJO: EnsureCreated no usa migraciones. En un proyecto real: dotnet ef migrations add Inicial + Database.Migrate().
using (var scope = app.Services.CreateScope())
{
    scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.EnsureCreated();
}

// PASO 5: pipeline HTTP.
app.UseExceptionHandler(); // excepción no controlada => 500 con ProblemDetails (necesita AddProblemDetails)

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.MapControllers();

app.Run();

// SIN ESTO NO FUNCIONA: WebApplicationFactory<Program> de los tests necesita ver esta clase.
// Si falta, el test no compila: "'Program' is inaccessible due to its protection level".
public partial class Program { }
