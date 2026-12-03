// PARA USAR ESTE ARCHIVO
// Qué hace: arranca la API de cuentas (registra servicios, crea la BD SQLite con datos semilla y mapea los controladores).
// Dónde va: raíz del proyecto CuentasApi/.
// Depende de: AppDbContext, AuditoriaService, TasaCambioService, appsettings.json.
// Registrar: aquí se registra todo (es el punto de entrada).

using CuentasApi.Data;
using CuentasApi.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddDbContext<AppDbContext>(
    options => options.UseSqlite(builder.Configuration.GetConnectionString("Cuentas")),
    ServiceLifetime.Singleton);

builder.Services.AddSingleton<IAuditoriaService, AuditoriaService>();
builder.Services.AddScoped<ITasaCambioService, TasaCambioService>();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.EnsureCreated();
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.MapControllers();

app.Run();
