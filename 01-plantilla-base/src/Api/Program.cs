// PARA USAR ESTE ARCHIVO
// Qué hace: arranque de la API: Serilog, base de datos con switch, DI, Swagger, errores, CORS y health check.
// Dónde va: src/Api/
// Depende de: Application (servicios, validadores) e Infrastructure (AppDbContext, repositorios).
// Registrar: cada entidad nueva necesita su repositorio y su servicio aquí (nueva-entidad.ps1 lo hace solo).

using System.Diagnostics;
using Api.Common;
using Application.Productos;
using FluentValidation;
using Infrastructure.Persistence;
using Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

// PASO 1: Serilog. Lee la sección "Serilog" de appsettings (consola + archivo en logs/).
builder.Host.UseSerilog((context, services, config) => config
    .ReadFrom.Configuration(context.Configuration)
    .ReadFrom.Services(services)
    .Enrich.FromLogContext());

// PASO 2: base de datos. CAMBIA AQUÍ: "BaseDeDatos:Proveedor" en appsettings.json = Sqlite | InMemory | SqlServer.
var proveedor = builder.Configuration["BaseDeDatos:Proveedor"] ?? "Sqlite";
builder.Services.AddDbContext<AppDbContext>(opciones =>
{
    switch (proveedor)
    {
        case "SqlServer":
            opciones.UseSqlServer(builder.Configuration.GetConnectionString("SqlServer"));
            break;
        case "InMemory":
            opciones.UseInMemoryDatabase("PlantillaBase");
            break;
        default:
            opciones.UseSqlite(builder.Configuration.GetConnectionString("Sqlite"));
            break;
    }
});

// PASO 3: servicios de la aplicación.
// SIN ESTO NO FUNCIONA: cada interfaz que pide un constructor tiene que estar aquí.
// Si falta, sale "Unable to resolve service for type 'Application.Productos.IProductoService'".
builder.Services.AddValidatorsFromAssemblyContaining<CrearProductoValidator>();
builder.Services.AddScoped<IProductoRepository, ProductoRepository>();
builder.Services.AddScoped<IProductoService, ProductoService>();
// NUEVA-ENTIDAD: servicios (nueva-entidad.ps1 agrega los registros arriba de esta línea; no la borres)

// PASO 4: API, Swagger, manejo de errores, CORS y health check.
builder.Services.AddControllers();
builder.Services.AddRouting(o => o.LowercaseUrls = true);   // ProductosController -> /api/productos
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new() { Title = "Plantilla Base API", Version = "v1" });   // CAMBIA AQUÍ: título
    // Muestra en Swagger los comentarios /// <summary> de los controllers (GenerateDocumentationFile en Api.csproj).
    var xml = Path.Combine(AppContext.BaseDirectory, $"{typeof(Program).Assembly.GetName().Name}.xml");
    if (File.Exists(xml))
        c.IncludeXmlComments(xml);
});
// OJO: AddProblemDetails() solo no pone el traceId en lo que escribe GlobalExceptionHandler; así sí lo lleva.
builder.Services.AddProblemDetails(opciones => opciones.CustomizeProblemDetails = contexto =>
    contexto.ProblemDetails.Extensions.TryAdd("traceId", Activity.Current?.Id ?? contexto.HttpContext.TraceIdentifier));
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

// CAMBIA AQUÍ: los orígenes del frontend van en appsettings.json -> "Cors:Origenes".
var origenes = builder.Configuration.GetSection("Cors:Origenes").Get<string[]>() ?? Array.Empty<string>();
builder.Services.AddCors(o => o.AddPolicy("Frontend", politica => politica
    .WithOrigins(origenes)
    .AllowAnyHeader()
    .AllowAnyMethod()));

builder.Services.AddHealthChecks().AddDbContextCheck<AppDbContext>();

var app = builder.Build();

// PASO 5: crear la base y cargar datos de ejemplo al arrancar.
// OJO: SQL Server usa migraciones (Migrate). Sqlite e InMemory usan EnsureCreated, que NO actualiza
// tablas existentes: si agregas una entidad con Sqlite, borra src/Api/app.db (nueva-entidad.ps1 lo hace).
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    if (db.Database.IsSqlServer())
        db.Database.Migrate();
    else
        db.Database.EnsureCreated();

    DatosSemilla.Cargar(db);
}

// PASO 6: pipeline de middlewares. OJO: el orden importa.
app.UseExceptionHandler();              // VA CONECTADO CON: Api/Common/GlobalExceptionHandler.cs
app.UseSerilogRequestLogging();         // una línea de log por request con método, ruta, status y tiempo

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();                 // http://localhost:5010/swagger
}

app.UseCors("Frontend");                // SIN ESTO NO FUNCIONA el frontend: error de CORS en el navegador
app.UseAuthorization();
app.MapControllers();
app.MapHealthChecks("/health");         // 200 "Healthy" si la base responde

app.Run();

// SIN ESTO NO FUNCIONA: los tests de integración usan WebApplicationFactory<Program>.
public partial class Program
{
}
