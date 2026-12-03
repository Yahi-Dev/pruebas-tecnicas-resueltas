// PARA USAR ESTE ARCHIVO
// Qué hace: arranque de la API de reportes (puerto 5180): licencia de QuestPDF, datos en memoria, controllers y la página
//           wwwroot/index.html para descargar el estado de cuenta desde el navegador.
// Dónde va: src/Reportes.Api/
// Depende de: Cuentas/CuentasEnMemoria.cs, EstadosCuenta/EstadoCuentaService.cs y Controllers/CuentasController.cs.

using QuestPDF.Infrastructure;
using Reportes.Api.Cuentas;
using Reportes.Api.EstadosCuenta;

// PASO 1: licencia de QuestPDF, una sola vez al arrancar y antes del primer PDF.
// SIN ESTO NO FUNCIONA: el primer PDF lanza "System.Exception: Please configure the QuestPDF license by setting
// 'QuestPDF.Settings.License' at application startup."
// OJO: Community es gratis para personas, ONG, proyectos de código abierto y empresas con menos de 1 millón de dólares
//      de ingresos al año. Si no aplica, hace falta Professional o Enterprise (questpdf.com/license).
QuestPDF.Settings.License = LicenseType.Community;

var builder = WebApplication.CreateBuilder(args);

// PASO 2: datos y servicio.
// CAMBIA AQUÍ: con base de datos, registra el DbContext y tu ICuentasRepositorio con EF Core como Scoped.
builder.Services.AddSingleton<ICuentasRepositorio>(CuentasEnMemoria.ConDatosDeEjemplo());
builder.Services.AddScoped<EstadoCuentaService>();

builder.Services.AddControllers();
builder.Services.AddProblemDetails();

var app = builder.Build();

// Un error no controlado responde 500 con ProblemDetails, sin detalles internos.
app.UseExceptionHandler();

// PASO 3: la página de descarga.
// SIN ESTO NO FUNCIONA: sin UseDefaultFiles, "/" responde 404 (habría que abrir /index.html); sin UseStaticFiles no se
// sirve nada de wwwroot. UseDefaultFiles va antes.
app.UseDefaultFiles();
app.UseStaticFiles();

app.MapControllers();

app.Run();

// SIN ESTO NO FUNCIONA: los tests de integración usan WebApplicationFactory<Program>.
public partial class Program
{
}
