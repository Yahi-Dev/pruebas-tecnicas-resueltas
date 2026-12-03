// PARA USAR ESTE ARCHIVO
// Qué hace: arranca la API de cuentas ya corregida: DbContext Scoped, opciones validadas al arrancar y cliente HTTP tipado.
// Dónde va: raíz del proyecto CuentasApi/.
// Depende de: AppDbContext, AuditoriaService, TasaCambioService (con TasaCambioOptions), appsettings.json.
// Registrar: aquí se registra todo; si agregas un servicio, ponlo en el PASO que le toca.

using CuentasApi.Data;
using CuentasApi.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

var builder = WebApplication.CreateBuilder(args);

// PASO 1: controladores y Swagger.
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// PASO 2: base de datos y servicios que la usan.
// OJO (error 2): antes era AddDbContext(..., ServiceLifetime.Singleton): un solo DbContext para todas las peticiones.
// DbContext no es thread-safe: con dos peticiones a la vez sale "A second operation was started on this context instance...",
// además acumula entidades en memoria y devuelve datos viejos. AddDbContext sin más = Scoped (uno nuevo por petición).
// Todo servicio que reciba el DbContext también va Scoped (AuditoriaService estaba como Singleton).
// CAMBIA AQUÍ: cadena "Cuentas" en appsettings.json (para SQL Server: UseSqlServer y el paquete .SqlServer).
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("Cuentas")));
builder.Services.AddScoped<IAuditoriaService, AuditoriaService>();

// PASO 3: configuración tipada y validada al arrancar.
// OJO (error 10): antes se leía configuration["TasaCambio:Url"] (la clave real es "UrlBase"), llegaba null y nadie lo
// validaba: la app arrancaba y fallaba en la primera llamada. Con ValidateOnStart, si la sección falta o la URL está mal,
// la app NO arranca y el mensaje dice qué campo es.
builder.Services.AddOptions<TasaCambioOptions>()
    .BindConfiguration(TasaCambioOptions.Seccion)
    .ValidateDataAnnotations()
    .ValidateOnStart();

// PASO 4: cliente HTTP tipado para el servicio de tasas.
// OJO (error 3): antes había new HttpClient() en cada llamada (con carga se agotan los sockets).
// AddHttpClient registra TasaCambioService como Transient y le inyecta un HttpClient que sale de IHttpClientFactory.
// OJO: no lo inyectes en un Singleton; capturaría el HttpClient para siempre y no vería cambios de DNS.
// SIN ESTO NO FUNCIONA: si registras TasaCambioService con AddScoped en vez de AddHttpClient, sale
// "Unable to resolve service for type 'System.Net.Http.HttpClient' while attempting to activate 'CuentasApi.Services.TasaCambioService'".
builder.Services.AddHttpClient<ITasaCambioService, TasaCambioService>((sp, http) =>
{
    var opciones = sp.GetRequiredService<IOptions<TasaCambioOptions>>().Value;
    http.BaseAddress = new Uri(opciones.UrlBase);
    http.Timeout = TimeSpan.FromSeconds(opciones.TimeoutSegundos);
});

var app = builder.Build();

// PASO 5: crear la BD con los datos semilla (para el ejercicio; en un proyecto real, migraciones).
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.EnsureCreated();
}

// PASO 6: pipeline HTTP.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.MapControllers();

app.Run();

// SIN ESTO NO FUNCIONA: los tests usan WebApplicationFactory<Program> y necesitan ver esta clase.
public partial class Program { }
