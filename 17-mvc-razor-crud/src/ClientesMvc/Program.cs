// PARA USAR ESTE ARCHIVO
// Qué hace: arranque de la app MVC (puerto 5170): EF Core con switch Sqlite/SqlServer, MVC con vistas Razor,
//           mensajes de validación en español, base con datos de ejemplo y ruta por defecto a Clientes.
// Dónde va: src/ClientesMvc/
// Depende de: Data/AppDbContext.cs, Data/DatosSemilla.cs y las vistas de Views/.

using System.Text.Encodings.Web;
using System.Text.Unicode;
using ClientesMvc.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.WebEncoders;

var builder = WebApplication.CreateBuilder(args);

// PASO 1: base de datos. CAMBIA AQUÍ: "BaseDeDatos:Proveedor" en appsettings.json = Sqlite | SqlServer.
var proveedor = builder.Configuration["BaseDeDatos:Proveedor"] ?? "Sqlite";
builder.Services.AddDbContext<AppDbContext>(opciones =>
{
    if (proveedor == "SqlServer")
        opciones.UseSqlServer(builder.Configuration.GetConnectionString("SqlServer"));
    else
        opciones.UseSqlite(builder.Configuration.GetConnectionString("Sqlite"));
});

// PASO 2: MVC con vistas. Los mensajes del model binding (dato mal escrito, campo vacío) en español.
builder.Services.AddControllersWithViews(opciones =>
{
    opciones.ModelBindingMessageProvider.SetValueMustNotBeNullAccessor(_ => "Este campo es obligatorio.");
    opciones.ModelBindingMessageProvider.SetAttemptedValueIsInvalidAccessor((valor, campo) => $"El valor '{valor}' no es válido para {campo}.");
    opciones.ModelBindingMessageProvider.SetValueIsInvalidAccessor(valor => $"El valor '{valor}' no es válido.");
    // Alternativa a poner [ValidateAntiForgeryToken] en cada POST: opciones.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
});

// OJO: sin esto Razor escribe "P&#xE9;rez" en el HTML en vez de "Pérez" (en pantalla se ve bien, pero ensucia el código
// fuente y los tests que buscan texto con tildes).
builder.Services.Configure<WebEncoderOptions>(o => o.TextEncoderSettings = new TextEncoderSettings(UnicodeRanges.All));

var app = builder.Build();

// PASO 3: crear la base y cargar datos de ejemplo.
// OJO: EnsureCreated no actualiza tablas que ya existen. Si cambias la entidad, borra clientes.db (o usa migraciones).
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.EnsureCreated();
    DatosSemilla.Cargar(db);
}

// PASO 4: pipeline. En Development se ve la página de error detallada; en producción, Views/Shared/Error.cshtml.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseRouting();

// SIN ESTO NO FUNCIONA: sin ruta convencional, MVC no encuentra /Clientes/Edit/5 (responde 404).
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Clientes}/{action=Index}/{id?}");

app.Run();

// SIN ESTO NO FUNCIONA: los tests de integración usan WebApplicationFactory<Program>.
public partial class Program
{
}
