// PARA USAR ESTE ARCHIVO
// Qué hace: arranque de la API de transferencias que sirve de "sujeto de prueba" para tests/Transferencias.Tests.
//           Puerto 5250, Swagger en /swagger, SQLite (transferencias.db).
// Dónde va: src/Transferencias.Api/Program.cs
// Depende de: Infrastructure/ (AppDbContext, ListaSancionesHttpClient, NotificadorLog), Application/ (servicio y reglas)
//             y Configuracion/ManejadorErrores.cs.
// VA CONECTADO CON: tests/Transferencias.Tests/Integracion/ApiFactory.cs, que cambia la BD, el reloj, el correo
//                   y la lista de sanciones de los PASOS 1 y 2.

using Microsoft.EntityFrameworkCore;
using Transferencias.Api.Application;
using Transferencias.Api.Configuracion;
using Transferencias.Api.Domain;
using Transferencias.Api.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

// PASO 1: base de datos. Los tests de integración quitan este registro y ponen SQLite en memoria.
// CAMBIA AQUÍ: con SQL Server sería UseSqlServer(...) y el paquete Microsoft.EntityFrameworkCore.SqlServer.
builder.Services.AddDbContext<AppDbContext>(opciones =>
    opciones.UseSqlite(builder.Configuration.GetConnectionString("Sqlite")));

// PASO 2: lo que se reemplaza en los tests: el reloj, el correo y el servicio HTTP externo.
// SIN ESTO NO FUNCIONA: si falta TimeProvider, la API no arranca en Development: "Unable to resolve service for type
// 'System.TimeProvider' while attempting to activate 'Transferencias.Api.Application.TransferenciaService'".
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<INotificador, NotificadorLog>();
builder.Services.AddHttpClient<IListaSancionesClient, ListaSancionesHttpClient>(cliente =>
{
    // CAMBIA AQUÍ: la URL sale de ListaSanciones:UrlBase en appsettings.json (con "/" al final).
    cliente.BaseAddress = new Uri(builder.Configuration["ListaSanciones:UrlBase"]!);
    cliente.Timeout = TimeSpan.FromSeconds(5);
});

// PASO 3: reglas (límite diario y monto que obliga a consultar la lista) y el servicio.
builder.Services.Configure<ReglasTransferencia>(builder.Configuration.GetSection(ReglasTransferencia.Seccion));
builder.Services.AddScoped<ITransferenciaService, TransferenciaService>();

// PASO 4: controllers, ProblemDetails para todos los errores y Swagger.
builder.Services.AddControllers();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ManejadorErrores>();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

// PASO 5: crea la BD si no existe y, solo en Development, siembra dos cuentas para probar en Swagger.
// OJO: los tests corren en el entorno "Testing" (ApiFactory), así que no reciben estas cuentas.
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.EnsureCreated();

    if (app.Environment.IsDevelopment() && !db.Cuentas.Any())
    {
        db.Cuentas.AddRange(
            new Cuenta { NumeroCuenta = "1000000001", Titular = "Ana Perez", Email = "ana.perez@correo.com", Saldo = 75_000m },
            new Cuenta { NumeroCuenta = "1000000002", Titular = "Luis Gomez", Email = "luis.gomez@correo.com", Saldo = 1_500m });
        db.SaveChanges();
    }
}

// PASO 6: middlewares. UseStatusCodePages da cuerpo ProblemDetails a los 404/405 de rutas que no existen.
app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.MapControllers();

app.Run();

// SIN ESTO NO FUNCIONA: WebApplicationFactory<Program> necesita que Program sea público. Si falta, el proyecto
// de tests no compila: "CS0122: 'Program' is inaccessible due to its protection level".
public partial class Program { }
