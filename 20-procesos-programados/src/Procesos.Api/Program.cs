// PARA USAR ESTE ARCHIVO
// Qué hace: arranque de la API (puerto 5200) con los dos procesos programados:
//           1) InteresesDiariosWorker: BackgroundService con PeriodicTimer (sin librerías).
//           2) PrestamosVencidosJob: trabajo recurrente de Hangfire con cron, reintentos y dashboard en /hangfire.
// Dónde va: src/Procesos.Api/
// Depende de: Hangfire.AspNetCore + Hangfire.InMemory 1.0.0 (en producción, Hangfire.SqlServer) y EF Core Sqlite.

using System.Text.Json.Serialization;
using Hangfire;
using Microsoft.EntityFrameworkCore;
using Procesos.Api.Datos;
using Procesos.Api.Procesos;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<AppDbContext>(o => o.UseSqlite(builder.Configuration.GetConnectionString("Procesos")));
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<ICalculadoraIntereses, CalculadoraIntereses>();
builder.Services.AddScoped<IServicioPrestamos, ServicioPrestamos>();
builder.Services.AddSingleton<RegistroEjecuciones>();

// PASO 1: el BackgroundService, con sus opciones validadas al arrancar.
builder.Services.AddOptions<InteresesOptions>()
    .BindConfiguration(InteresesOptions.Seccion)
    .ValidateDataAnnotations()
    .ValidateOnStart();
builder.Services.AddHostedService<InteresesDiariosWorker>();

// PASO 2: Hangfire. El almacenamiento guarda los trabajos, los reintentos y el historial.
// CAMBIA AQUÍ: en producción .UseSqlServerStorage(cadena) (paquete Hangfire.SqlServer). En memoria se pierde todo al
// reiniciar y no sirve con varios servidores.
builder.Services.AddHangfire(configuracion => configuracion
    .SetDataCompatibilityLevel(CompatibilityLevel.Version_180)
    .UseSimpleAssemblyNameTypeSerializer()
    .UseRecommendedSerializerSettings()
    .UseInMemoryStorage());
// SIN ESTO NO FUNCIONA: sin AddHangfireServer los trabajos se encolan pero nadie los ejecuta (quedan en "Enqueued").
builder.Services.AddHangfireServer();

builder.Services.AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

// PASO 3: crear la base SQLite y los datos de ejemplo.
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.EnsureCreatedAsync();
    var hoy = DateOnly.FromDateTime(app.Services.GetRequiredService<TimeProvider>().GetLocalNow().DateTime);
    await AppDbContext.SembrarAsync(db, hoy);
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// PASO 4: dashboard y trabajo recurrente.
// OJO: por defecto el dashboard solo abre desde la misma máquina (localhost). En un servidor hay que protegerlo con
//      DashboardOptions.Authorization; si no, cualquiera podría ver o relanzar trabajos.
app.UseHangfireDashboard("/hangfire");

// AddOrUpdate con un id fijo: al reiniciar actualiza el mismo trabajo en vez de crear otro.
// CAMBIA AQUÍ: el cron y la zona horaria. "5 0 * * *" = todos los días a las 00:05.
app.Services.GetRequiredService<IRecurringJobManager>().AddOrUpdate<PrestamosVencidosJob>(
    PrestamosVencidosJob.IdRecurrente,
    job => job.EjecutarAsync(CancellationToken.None),   // Hangfire cambia este token por el suyo al ejecutarlo
    app.Configuration["Procesos:PrestamosVencidos:Cron"] ?? "5 0 * * *",
    new RecurringJobOptions { TimeZone = TimeZoneInfo.FindSystemTimeZoneById("America/Santo_Domingo") });

app.MapControllers();

app.Run();

// SIN ESTO NO FUNCIONA: los tests de integración usan WebApplicationFactory<Program>.
public partial class Program
{
}
