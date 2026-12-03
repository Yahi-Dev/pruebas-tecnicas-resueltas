# Chuleta .NET 8 + EF Core + SQL Server

Todo lo esencial en una sola página. Busca con Ctrl+F: `SIN ESTO NO FUNCIONA`, `OJO`, `CAMBIA AQUÍ`.

1. [Comandos de dotnet CLI](#1-comandos-de-dotnet-cli)
2. [Comandos de EF Core (migraciones)](#2-comandos-de-ef-core-migraciones)
3. [Program.cs mínimo](#3-programcs-mínimo)
4. [DbContext mínimo](#4-dbcontext-mínimo)
5. [Controller mínimo y códigos HTTP](#5-controller-mínimo-y-códigos-http)
6. [Inyección de dependencias: AddScoped vs AddTransient vs AddSingleton](#6-inyección-de-dependencias-addscoped-vs-addtransient-vs-addsingleton)
7. [Los 15 errores más comunes de .NET y EF Core](#7-los-15-errores-más-comunes-de-net-y-ef-core)
8. [async / await](#8-async--await)
9. [try / catch](#9-try--catch)
10. [Interfaces vs clases abstractas](#10-interfaces-vs-clases-abstractas)
11. [Value types vs reference types](#11-value-types-vs-reference-types)
12. [Preguntas teóricas típicas](#12-preguntas-teóricas-típicas)
13. [CÓMO DIAGNOSTICAR UN PROBLEMA](#13-cómo-diagnosticar-un-problema)
14. [MILLA EXTRA EN UNA PRUEBA TÉCNICA](#14-milla-extra-en-una-prueba-técnica)

---

## 1. Comandos de dotnet CLI

```bash
dotnet --list-sdks                         # SDKs instalados (necesito 8.0.x)
dotnet new list                            # plantillas disponibles

# Solución con capas (CAMBIA AQUÍ: "Banco")
dotnet new sln -n Banco                    # OJO: con SDK 9.0.200+ / 10 agrega --format sln si quieres .sln clásico
dotnet new webapi    -n Banco.Api            -o src/Banco.Api --use-controllers   # API con controllers (sin el flag crea minimal API)
dotnet new classlib  -n Banco.Domain         -o src/Banco.Domain
dotnet new classlib  -n Banco.Application    -o src/Banco.Application
dotnet new classlib  -n Banco.Infrastructure -o src/Banco.Infrastructure
dotnet new xunit     -n Banco.Tests          -o tests/Banco.Tests
dotnet sln add src/Banco.Api src/Banco.Domain src/Banco.Application src/Banco.Infrastructure tests/Banco.Tests

# Referencias entre proyectos (la dependencia apunta hacia adentro: Api -> Application -> Domain)
dotnet add src/Banco.Application    reference src/Banco.Domain
dotnet add src/Banco.Infrastructure reference src/Banco.Application
dotnet add src/Banco.Api            reference src/Banco.Application src/Banco.Infrastructure
dotnet add tests/Banco.Tests        reference src/Banco.Api

# Paquetes (fija la versión 8.0.x si el proyecto es net8.0)
dotnet add src/Banco.Infrastructure package Microsoft.EntityFrameworkCore.SqlServer --version 8.0.34
dotnet add src/Banco.Api package Microsoft.EntityFrameworkCore.Design --version 8.0.34
dotnet list package                        # ver paquetes instalados
dotnet list package --outdated

# Día a día
dotnet restore
dotnet build
dotnet run --project src/Banco.Api
dotnet watch --project src/Banco.Api       # recarga al guardar
dotnet test
dotnet test --filter "FullyQualifiedName~CuentaService"   # solo esos tests
dotnet test --logger "console;verbosity=detailed"
dotnet clean
dotnet publish src/Banco.Api -c Release -o publish

# Secretos fuera del appsettings (desarrollo)
dotnet user-secrets init --project src/Banco.Api
dotnet user-secrets set "ConnectionStrings:Default" "Server=...;" --project src/Banco.Api

dotnet dev-certs https --trust             # si el navegador se queja del certificado https
```

---

## 2. Comandos de EF Core (migraciones)

```bash
dotnet tool install --global dotnet-ef --version 8.0.34    # una sola vez por máquina
dotnet ef --version

# -p = proyecto donde está el DbContext / -s = proyecto que arranca (tiene appsettings y Program.cs)
dotnet ef migrations add Inicial      -p src/Banco.Infrastructure -s src/Banco.Api -o Persistence/Migrations
dotnet ef database update             -p src/Banco.Infrastructure -s src/Banco.Api
dotnet ef migrations list             -p src/Banco.Infrastructure -s src/Banco.Api
dotnet ef migrations remove           -p src/Banco.Infrastructure -s src/Banco.Api   # quita la última si NO se aplicó
dotnet ef database update Inicial     -p src/Banco.Infrastructure -s src/Banco.Api   # volver a una migración anterior
dotnet ef database update 0           -p src/Banco.Infrastructure -s src/Banco.Api   # deshacer todas
dotnet ef migrations script --idempotent -o script.sql -p src/Banco.Infrastructure -s src/Banco.Api  # SQL para el DBA
dotnet ef database drop -f            -p src/Banco.Infrastructure -s src/Banco.Api

# Database first: crear entidades y DbContext desde una base existente
dotnet ef dbcontext scaffold "Server=(localdb)\MSSQLLocalDB;Database=Banco;Trusted_Connection=True;TrustServerCertificate=True" Microsoft.EntityFrameworkCore.SqlServer -o Models -c BancoContext -p src/Banco.Infrastructure -s src/Banco.Api
```

En la Consola del Administrador de Paquetes de Visual Studio (proyecto predeterminado = Infrastructure, proyecto de inicio = Api):

```powershell
Add-Migration Inicial
Update-Database
Remove-Migration
Script-Migration -Idempotent
```

OJO:
- SIN ESTO NO FUNCIONA: el proyecto de arranque (`-s`) necesita `Microsoft.EntityFrameworkCore.Design`. Si falta: *Your startup project 'X' doesn't reference Microsoft.EntityFrameworkCore.Design*.
- La versión de `dotnet-ef` debería ser igual o mayor que la de EF Core del proyecto.
- Aplicar migraciones al arrancar (solo desarrollo): `db.Database.Migrate();`. Para demos sin migraciones: `db.Database.EnsureCreated();` (no mezclar las dos).

Cadenas de conexión típicas (en JSON la barra invertida va doble):

```json
"ConnectionStrings": {
  "LocalDb":   "Server=(localdb)\\MSSQLLocalDB;Database=Banco;Trusted_Connection=True;TrustServerCertificate=True",
  "Express":   "Server=.\\SQLEXPRESS;Database=Banco;Trusted_Connection=True;TrustServerCertificate=True",
  "SqlAuth":   "Server=localhost,1433;Database=Banco;User Id=sa;Password=TuClave123!;TrustServerCertificate=True",
  "Sqlite":    "Data Source=banco.db"
}
```

---

## 3. Program.cs mínimo

```csharp
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// PASO 1: servicios (DI)
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddProblemDetails();

// SIN ESTO NO FUNCIONA: registrar el DbContext. Si falta: "Unable to resolve service for type 'AppDbContext'".
// CAMBIA AQUÍ: nombre de la cadena de conexión
builder.Services.AddDbContext<AppDbContext>(o =>
    o.UseSqlServer(builder.Configuration.GetConnectionString("Default")));

// SIN ESTO NO FUNCIONA: cada interfaz que pide un constructor tiene que estar registrada.
builder.Services.AddScoped<ICuentaService, CuentaService>();

builder.Services.AddCors(o => o.AddPolicy("Frontend", p =>
    p.WithOrigins("http://localhost:4200", "http://localhost:5173").AllowAnyHeader().AllowAnyMethod()));

var app = builder.Build();

// PASO 2: pipeline de middlewares. OJO: el orden importa.
app.UseExceptionHandler();          // errores no controlados -> ProblemDetails 500
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
app.UseHttpsRedirection();
app.UseCors("Frontend");            // antes de auth y de MapControllers
app.UseAuthentication();            // primero quién eres
app.UseAuthorization();             // luego qué puedes hacer
app.MapControllers();

app.Run();

public partial class Program { }    // para WebApplicationFactory<Program> en los tests de integración
```

---

## 4. DbContext mínimo

```csharp
using Microsoft.EntityFrameworkCore;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    // CAMBIA AQUÍ: un DbSet por entidad (tabla)
    public DbSet<Cliente> Clientes => Set<Cliente>();
    public DbSet<Cuenta> Cuentas => Set<Cuenta>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Cuenta>(e =>
        {
            e.HasKey(c => c.Id);
            e.Property(c => c.Numero).HasMaxLength(20).IsRequired();
            e.HasIndex(c => c.Numero).IsUnique();
            e.Property(c => c.Saldo).HasPrecision(18, 2);     // OJO: sin esto, warning y riesgo de truncar decimales
            e.Property(c => c.RowVersion).IsRowVersion();     // concurrencia optimista (SQL Server)
            e.HasOne(c => c.Cliente)
             .WithMany(cl => cl.Cuentas)
             .HasForeignKey(c => c.ClienteId)
             .OnDelete(DeleteBehavior.Restrict);              // no borrar en cascada cuentas al borrar cliente
        });
    }
}

public class Cliente
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string Cedula { get; set; } = string.Empty;
    public List<Cuenta> Cuentas { get; set; } = new();
}

public class Cuenta
{
    public int Id { get; set; }
    public string Numero { get; set; } = string.Empty;
    public decimal Saldo { get; set; }
    public int ClienteId { get; set; }
    public Cliente? Cliente { get; set; }
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();
}
```

Consultas EF Core que siempre uso:

```csharp
var cuenta = await _db.Cuentas.FindAsync(id);                                   // por PK (usa la caché del contexto)
var dto = await _db.Cuentas.AsNoTracking()                                      // solo lectura: más rápido
    .Where(c => c.ClienteId == clienteId)
    .OrderBy(c => c.Numero)
    .Skip((pagina - 1) * tamano).Take(tamano)                                   // paginar EN la base de datos
    .Select(c => new CuentaDto(c.Id, c.Numero, c.Saldo, c.Cliente!.Nombre))    // proyección: solo columnas necesarias
    .ToListAsync(ct);
var existe = await _db.Cuentas.AnyAsync(c => c.Numero == numero, ct);           // Any, no Count() > 0
var conHijos = await _db.Clientes.Include(c => c.Cuentas).FirstOrDefaultAsync(c => c.Id == id, ct);
await _db.Cuentas.Where(c => c.Saldo == 0).ExecuteDeleteAsync(ct);              // DELETE masivo sin cargar entidades
await _db.Cuentas.Where(c => c.Id == id)
    .ExecuteUpdateAsync(s => s.SetProperty(c => c.Saldo, c => c.Saldo + monto), ct); // UPDATE atómico
Console.WriteLine(query.ToQueryString());                                       // ver el SQL que manda EF
```

---

## 5. Controller mínimo y códigos HTTP

```csharp
using Microsoft.AspNetCore.Mvc;

[ApiController]                       // validación automática del modelo -> 400 con ValidationProblemDetails
[Route("api/[controller]")]           // CuentasController -> api/cuentas
public class CuentasController : ControllerBase
{
    private readonly ICuentaService _service;

    public CuentasController(ICuentaService service) => _service = service;

    [HttpGet]
    public async Task<ActionResult<List<CuentaDto>>> Listar(CancellationToken ct)
        => Ok(await _service.ListarAsync(ct));

    [HttpGet("{id:int}")]
    public async Task<ActionResult<CuentaDto>> Obtener(int id, CancellationToken ct)
    {
        var cuenta = await _service.ObtenerAsync(id, ct);
        return cuenta is null ? NotFound() : Ok(cuenta);
    }

    [HttpPost]
    public async Task<ActionResult<CuentaDto>> Crear(CrearCuentaDto dto, CancellationToken ct)
    {
        var creada = await _service.CrearAsync(dto, ct);
        return CreatedAtAction(nameof(Obtener), new { id = creada.Id }, creada);   // 201 + header Location
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Actualizar(int id, ActualizarCuentaDto dto, CancellationToken ct)
        => await _service.ActualizarAsync(id, dto, ct) ? NoContent() : NotFound();

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Eliminar(int id, CancellationToken ct)
        => await _service.EliminarAsync(id, ct) ? NoContent() : NotFound();
}

public record CuentaDto(int Id, string Numero, decimal Saldo, string Titular);
public record CrearCuentaDto(string Numero, int ClienteId, decimal SaldoInicial);
public record ActualizarCuentaDto(string Numero);
```

| Código | Cuándo | En el controller |
|---|---|---|
| 200 OK | GET con datos, POST que no crea | `Ok(x)` |
| 201 Created | POST que crea (con Location) | `CreatedAtAction(...)` |
| 204 No Content | PUT / DELETE exitosos | `NoContent()` |
| 400 Bad Request | datos inválidos | `BadRequest()` / `ValidationProblem()` |
| 401 Unauthorized | sin token o token inválido | lo devuelve `[Authorize]` |
| 403 Forbidden | autenticado pero sin permiso (rol) | `Forbid()` |
| 404 Not Found | no existe el recurso | `NotFound()` |
| 409 Conflict | duplicado o concurrencia (RowVersion) | `Conflict()` |
| 422 Unprocessable Entity | regla de negocio (saldo insuficiente) | `UnprocessableEntity()` |
| 429 Too Many Requests | rate limiting | middleware |
| 500 Internal Server Error | bug / excepción no controlada | manejador global |
| 503 Service Unavailable | dependencia caída | health check / manejador |

---

## 6. Inyección de dependencias: AddScoped vs AddTransient vs AddSingleton

| Ciclo de vida | Instancia | Úsalo para | Ejemplos |
|---|---|---|---|
| `AddTransient` | nueva cada vez que se pide | servicios livianos y sin estado | validadores, calculadoras, mappers |
| `AddScoped` | una por request HTTP | todo lo que usa DbContext | servicios de negocio, repositorios, `AppDbContext` (AddDbContext lo registra Scoped) |
| `AddSingleton` | una para toda la aplicación | estado compartido y thread-safe | caché, configuración, `TimeProvider`, clientes de colas |

```csharp
builder.Services.AddScoped<ICuentaService, CuentaService>();
builder.Services.AddScoped<ICuentaRepository, CuentaRepository>();
builder.Services.AddTransient<ICalculadoraComision, CalculadoraComision>();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddMemoryCache();                                                   // IMemoryCache (singleton)
builder.Services.Configure<SmtpOptions>(builder.Configuration.GetSection("Smtp"));  // IOptions<SmtpOptions>
builder.Services.AddHttpClient<ITasaCambioClient, TasaCambioClient>(c =>            // HttpClient bien hecho
    c.BaseAddress = new Uri(builder.Configuration["TasasApi:BaseUrl"]!));
builder.Services.AddHostedService<CalculoInteresesWorker>();                          // BackgroundService
builder.Services.AddValidatorsFromAssemblyContaining<CrearCuentaValidator>();        // FluentValidation
```

OJO (dependencia cautiva): un Singleton NO puede recibir un Scoped (como el DbContext).
Error: *Cannot consume scoped service 'AppDbContext' from singleton 'X'*. Solución: hazlo Scoped o crea un scope:

```csharp
// Dentro de un BackgroundService (que es Singleton)
using var scope = _scopeFactory.CreateScope();                 // IServiceScopeFactory inyectado
var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
```

---

## 7. Los 15 errores más comunes de .NET y EF Core

| # | Error (mensaje) | Causa | Solución |
|---|---|---|---|
| 1 | `Unable to resolve service for type 'ICuentaService' while attempting to activate 'CuentasController'.` | La interfaz no está registrada en DI | `builder.Services.AddScoped<ICuentaService, CuentaService>();` en Program.cs |
| 2 | `Cannot consume scoped service 'AppDbContext' from singleton 'X'.` | Un Singleton depende de un Scoped | Registra X como Scoped o usa `IServiceScopeFactory` |
| 3 | `A second operation was started on this context instance before a previous operation completed.` | El mismo DbContext usado en paralelo: falta un `await`, `Task.WhenAll` con el mismo contexto o DbContext Singleton | `await` en cada llamada; un DbContext por request; nunca compartirlo entre hilos |
| 4 | `Object reference not set to an instance of an object.` (NullReferenceException) | `FirstOrDefault` devolvió null, navegación sin `Include`, config que no existe | Validar `is null` y devolver 404; `Include` o proyección; `?.`; leer config con Options y validarla |
| 5 | `The instance of entity type 'Cuenta' cannot be tracked because another instance with the same key value for {'Id'} is already being tracked.` | `Update(dto mapeado)` de una entidad que ya está cargada en el contexto | Cargar la entidad y modificar sus propiedades; o `AsNoTracking()` en la lectura previa |
| 6 | `A possible object cycle was detected.` (JsonException) | Devolver entidades con navegaciones en los dos sentidos | Devolver DTOs con `Select`; como parche `ReferenceHandler.IgnoreCycles` |
| 7 | `A network-related or instance-specific error occurred while establishing a connection to SQL Server.` | Nombre de servidor mal, SQL Server apagado, puerto o firewall | Revisar `Server=`; `sqllocaldb start MSSQLLocalDB`; probar la cadena en SSMS |
| 8 | `The certificate chain was issued by an authority that is not trusted.` | Microsoft.Data.SqlClient 4+ cifra por defecto | Agregar `TrustServerCertificate=True` a la cadena (desarrollo) |
| 9 | `Cannot open database "Banco" requested by the login. The login failed.` / `Invalid object name 'Cuentas'.` | La base o las tablas no existen: migraciones sin aplicar | `dotnet ef database update -p ... -s ...` o `db.Database.Migrate()` al arrancar |
| 10 | `Your startup project 'X' doesn't reference Microsoft.EntityFrameworkCore.Design.` / `Unable to create a 'DbContext' of type ...` | Falta el paquete Design o `dotnet ef` no sabe qué proyecto arranca | Agregar el paquete al proyecto Api; pasar `-p` y `-s`; revisar `AddDbContext` |
| 11 | `The LINQ expression '...' could not be translated.` | Método de C# dentro del `Where` que EF no sabe convertir a SQL | Reescribir con operaciones traducibles; si no, filtrar primero en la BD y luego `AsEnumerable()` |
| 12 | `No store type was specified for the decimal property 'Saldo'...` (warning) | `decimal` sin precisión | `HasPrecision(18, 2)` o `[Precision(18, 2)]` |
| 13 | `The DELETE statement conflicted with the REFERENCE constraint "FK_..."` / `... may cause cycles or multiple cascade paths.` | Borrar un padre con hijos, o dos caminos de borrado en cascada | `OnDelete(DeleteBehavior.Restrict)` y borrar hijos primero; o borrado lógico |
| 14 | `Cannot insert duplicate key row in object 'dbo.Cuentas' with unique index 'IX_Cuentas_Numero'.` | Violación de índice único (DbUpdateException) | Validar antes con `AnyAsync` y devolver 409; capturar `DbUpdateException` |
| 15 | `The database operation was expected to affect 1 row(s), but actually affected 0 row(s)...` (DbUpdateConcurrencyException) | Otro usuario cambió el registro (RowVersion distinto) | Capturar la excepción y devolver 409; el cliente recarga y reintenta |

Otros que salen mucho:

| Error | Causa | Solución |
|---|---|---|
| `...has been blocked by CORS policy: No 'Access-Control-Allow-Origin' header...` | Falta `AddCors`/`UseCors`, origen mal escrito u orden incorrecto | Policy con el origen exacto (`http://localhost:4200`, sin `/` final) y `app.UseCors(...)` antes de `MapControllers` |
| `No authenticationScheme was specified, and there was no DefaultChallengeScheme found.` | `[Authorize]` sin `AddAuthentication` | `AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(...)` |
| Swagger: `Failed to load API definition` / `Ambiguous HTTP method for action` | Método público del controller sin `[HttpGet]`/`[HttpPost]`, o dos rutas iguales | Poner el atributo HTTP o `[NonAction]`; revisar rutas duplicadas |
| `HTTP Error 500.30 - ASP.NET Core app failed to start` | Excepción al arrancar (DI, config, BD) | Ver la consola/logs; correr con `ASPNETCORE_ENVIRONMENT=Development` |
| `The entity type 'X' requires a primary key to be defined.` | Entidad sin `Id` ni `[Key]` | Agregar `Id` / `HasKey`; para vistas `HasNoKey()` |

---

## 8. async / await

```csharp
// BIEN: async de punta a punta, con CancellationToken
public async Task<CuentaDto?> ObtenerAsync(int id, CancellationToken ct)
{
    var cuenta = await _db.Cuentas.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id, ct);
    return cuenta is null ? null : new CuentaDto(cuenta.Id, cuenta.Numero, cuenta.Saldo, "");
}

// Dos llamadas independientes en paralelo (OJO: nunca con el mismo DbContext)
var tasaTask = _tasas.ObtenerAsync("USD", ct);
var clienteTask = _clientesApi.ObtenerAsync(id, ct);
await Task.WhenAll(tasaTask, clienteTask);
var tasa = await tasaTask;          // ya terminó, el await no espera
var cliente = await clienteTask;

// MAL                                         // BIEN
public async void Guardar() { ... }            // public async Task GuardarAsync() { ... }
var x = ObtenerAsync().Result;                 // var x = await ObtenerAsync();
ObtenerAsync().Wait();                         // await ObtenerAsync();
_ = EnviarCorreoAsync();                       // await EnviarCorreoAsync();  (o una cola/BackgroundService)
```

OJO:
- `async void` solo en event handlers: sus excepciones no se pueden capturar y pueden tumbar el proceso.
- `.Result` / `.Wait()` bloquean un hilo del pool (bajo carga = thread starvation) y en apps con SynchronizationContext (WinForms, ASP.NET clásico) causan deadlock.
- Sin `await` la excepción se pierde y el código sigue antes de que termine (warning CS4014).
- `Task.Run` es para trabajo de CPU, no hace más rápido el I/O.
- Un método `async` sin ningún `await` da warning CS1998: o le quitas `async` o devuelves `Task.FromResult(x)`.

---

## 9. try / catch

```csharp
try
{
    await _service.TransferirAsync(dto, ct);
    return Ok();
}
catch (SaldoInsuficienteException ex)                 // primero la excepción más específica
{
    _logger.LogWarning(ex, "Saldo insuficiente en la cuenta {CuentaId}", dto.CuentaOrigenId);
    return UnprocessableEntity(ex.Message);
}
catch (DbUpdateConcurrencyException)
{
    return Conflict("La cuenta cambió mientras se procesaba. Intenta de nuevo.");
}
catch (Exception ex) when (ex is not OperationCanceledException)
{
    _logger.LogError(ex, "Error inesperado en transferencia {@Dto}", dto);
    throw;                                            // OJO: throw; conserva el stack trace, throw ex; lo pierde
}
finally
{
    // siempre se ejecuta; para liberar recursos mejor usar using / await using
}

public class SaldoInsuficienteException : Exception
{
    public SaldoInsuficienteException(decimal saldo, decimal monto)
        : base($"Saldo insuficiente. Saldo: {saldo:N2}, monto: {monto:N2}.") { }
}
```

OJO:
- Nunca `catch { }` vacío: el error desaparece y nadie se entera.
- No usar excepciones para el flujo normal (validaciones): ahí va un patrón Result o `ValidationProblem`.
- En una API, lo no controlado lo atrapa un manejador global (`IExceptionHandler` + `AddProblemDetails`), no un try/catch en cada endpoint.

---

## 10. Interfaces vs clases abstractas

```csharp
// Interfaz: un contrato. Dice QUÉ se puede hacer, no CÓMO.
public interface INotificador
{
    Task EnviarAsync(string destino, string mensaje, CancellationToken ct);
}

public class NotificadorCorreo : INotificador { /* SMTP */ public Task EnviarAsync(string d, string m, CancellationToken ct) => Task.CompletedTask; }
public class NotificadorSms : INotificador { /* API SMS */ public Task EnviarAsync(string d, string m, CancellationToken ct) => Task.CompletedTask; }

// Clase abstracta: base con código común. Dice QUÉ ES ("una CuentaAhorro ES una Cuenta").
public abstract class Cuenta
{
    public decimal Saldo { get; protected set; }

    public void Depositar(decimal monto)              // comportamiento compartido
    {
        if (monto <= 0) throw new ArgumentException("El monto debe ser mayor que cero.");
        Saldo += monto;
    }

    public abstract decimal CalcularInteresMensual(); // cada hija lo implementa
}

public class CuentaAhorro : Cuenta
{
    public override decimal CalcularInteresMensual() => Math.Round(Saldo * 0.02m / 12, 2);
}
```

| | Interfaz | Clase abstracta |
|---|---|---|
| Una clase puede tener... | muchas | solo una (herencia simple) |
| Campos / estado | no | sí |
| Constructor | no | sí |
| Código | solo default interface methods (C# 8+) | métodos concretos + abstractos + virtuales |
| Cuándo | capacidad o contrato ("puede notificar"); para DI y mocks | base común con código compartido entre tipos muy parecidos |

Frase para el evaluador: *"Uso interfaces para desacoplar y poder probar con mocks; uso una clase abstracta cuando varias clases comparten estado y comportamiento y solo cambia una parte."*

---

## 11. Value types vs reference types

```csharp
int a = 5;
int b = a;          // se copia el valor
b = 10;             // a sigue valiendo 5

var c1 = new Cuenta();
var c2 = c1;        // se copia la referencia: es el MISMO objeto
c2.Depositar(100);  // c1.Saldo también es 100

public struct Coordenada { public double Lat; public double Lon; }          // value type
public readonly record struct Monto(decimal Valor, string Moneda);          // value type inmutable
public record Dinero(decimal Monto, string Moneda);                          // reference type con igualdad por valor
```

| | Value type | Reference type |
|---|---|---|
| Ejemplos | `int`, `decimal`, `bool`, `DateTime`, `Guid`, `enum`, `struct` | `class`, `string`, arrays, `record`, `List<T>`, delegados |
| Qué guarda la variable | el valor | una referencia al objeto en el heap |
| Al asignar o pasar a un método | se copia el valor | se copia la referencia (mismo objeto) |
| Puede ser null | no (salvo `int?` = `Nullable<int>`) | sí |
| Igualdad `==` | por valor | por referencia (salvo `string` y `record`) |

OJO:
- `string` es reference type pero inmutable: cada cambio crea un string nuevo (en bucles usa `StringBuilder`).
- Boxing: meter un value type en `object` crea una copia en el heap (más memoria y GC).
- Dinero SIEMPRE en `decimal`, nunca `double` (`0.1 + 0.2 != 0.3` en double).

---

## 12. Preguntas teóricas típicas

**¿Qué es REST?**
Un estilo de arquitectura sobre HTTP: los recursos se identifican con URLs (`/api/cuentas/5`), se usan los verbos con su significado (GET leer, POST crear, PUT reemplazar, PATCH modificar parcial, DELETE borrar), es sin estado (cada request trae todo lo necesario, por ejemplo el token), se intercambian representaciones (JSON) y se responden códigos de estado estándar. GET, PUT y DELETE son idempotentes; POST no.

**IEnumerable vs IQueryable**
`IEnumerable<T>` recorre datos que ya están en memoria (LINQ to Objects): el filtro corre en C#. `IQueryable<T>` arma un árbol de expresión que el proveedor (EF Core) traduce a SQL: el filtro corre en la base de datos. OJO: un `ToList()` o `AsEnumerable()` antes del `Where` trae toda la tabla a memoria.

```csharp
var malo  = _db.Cuentas.ToList().Where(c => c.Saldo > 1000);   // SELECT * de toda la tabla y filtra en C#
var bueno = _db.Cuentas.Where(c => c.Saldo > 1000).ToList();   // WHERE Saldo > 1000 en SQL
```

**Inyección de dependencias**
Una clase recibe lo que necesita (por constructor) en vez de crearlo con `new`. El contenedor de ASP.NET Core crea los objetos y maneja su ciclo de vida. Ganas bajo acoplamiento, puedes cambiar una implementación sin tocar a quien la usa y puedes probar con mocks. Es la forma práctica de aplicar la D de SOLID.

**Middleware**
Piezas en cadena que procesan cada request y su response (el pipeline). Cada una puede hacer algo antes y después de llamar a la siguiente, o cortar la cadena. El orden de registro es el orden de ejecución: manejo de errores → HTTPS → CORS → autenticación → autorización → endpoints.

```csharp
app.Use(async (context, next) =>
{
    var inicio = Stopwatch.GetTimestamp();
    await next(context);                                   // llama al siguiente middleware
    var ms = Stopwatch.GetElapsedTime(inicio).TotalMilliseconds;
    app.Logger.LogInformation("{Metodo} {Ruta} -> {Status} en {Ms} ms",
        context.Request.Method, context.Request.Path, context.Response.StatusCode, ms);
});
```

**ACID**
- **Atomicidad**: la transacción se hace completa o no se hace (transferencia: débito y crédito juntos).
- **Consistencia**: pasa de un estado válido a otro válido (se cumplen FK, CHECK, reglas).
- **Aislamiento**: transacciones simultáneas no ven los cambios a medias de otras.
- **Durabilidad**: lo confirmado (COMMIT) sobrevive aunque se caiga el servidor.

**Niveles de aislamiento (SQL Server)**

| Nivel | Lectura sucia | Lectura no repetible | Fantasmas | Comentario |
|---|---|---|---|---|
| READ UNCOMMITTED | sí | sí | sí | equivale a `WITH (NOLOCK)`; lees datos que pueden revertirse |
| READ COMMITTED | no | sí | sí | **por defecto** en SQL Server |
| REPEATABLE READ | no | no | sí | bloquea las filas leídas hasta el final |
| SERIALIZABLE | no | no | no | el más seguro y el que más bloquea |
| SNAPSHOT | no | no | no | versiona filas en tempdb: los lectores no bloquean a los escritores |

```sql
SET TRANSACTION ISOLATION LEVEL SERIALIZABLE;
BEGIN TRAN;
    -- ...
COMMIT;
```

```csharp
await using var tx = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
// ... cambios + SaveChangesAsync
await tx.CommitAsync(ct);
```

**Otras preguntas rápidas**

| Pregunta | Respuesta corta |
|---|---|
| `const` vs `readonly` | `const` se fija al compilar; `readonly` se asigna en el constructor |
| `abstract` vs `virtual` | `abstract` obliga a la hija a implementarlo; `virtual` trae implementación que la hija puede sobrescribir |
| `PUT` vs `PATCH` | PUT reemplaza el recurso completo; PATCH cambia solo algunos campos |
| `401` vs `403` | 401 no sé quién eres; 403 sé quién eres pero no tienes permiso |
| Índice clustered vs non-clustered | clustered ordena físicamente la tabla (uno por tabla, normalmente la PK); non-clustered es una estructura aparte que apunta a las filas (varios por tabla) |
| `DELETE` vs `TRUNCATE` vs `DROP` | DELETE borra filas (con WHERE, dispara triggers); TRUNCATE vacía la tabla rápido; DROP elimina la tabla |
| `WHERE` vs `HAVING` | WHERE filtra filas antes de agrupar; HAVING filtra grupos después del GROUP BY |
| `UNION` vs `UNION ALL` | UNION quita duplicados (más lento); UNION ALL los deja |
| Concurrencia optimista vs pesimista | optimista: no bloqueo y detecto el conflicto al guardar (RowVersion); pesimista: bloqueo la fila al leer (`UPDLOCK`) |
| Idempotencia | repetir la misma operación da el mismo resultado; clave en pagos (clave de idempotencia) y mensajes duplicados |
| Monolito vs microservicios | monolito: un despliegue, más simple; microservicios: despliegue y escalado independientes a cambio de complejidad (red, consistencia eventual, observabilidad) |
| JWT | token firmado `header.payload.firma`; el servidor valida la firma y no guarda sesión |
| SOLID | S una razón para cambiar; O abierto a extensión, cerrado a modificación; L las hijas sustituyen a la base sin sorpresas; I interfaces pequeñas; D depender de abstracciones |

---

## 13. CÓMO DIAGNOSTICAR UN PROBLEMA

### Una API o servicio que falla

1. **Reproducir**: ¿qué request exacto? (método, URL, body, headers, usuario). Repetirlo con Swagger, Postman, curl o un archivo `.http`. ¿Falla siempre o a veces? ¿Desde cuándo? ¿Qué cambió (despliegue, configuración, datos)?
2. **Leer el error completo**: el status y el ProblemDetails de la respuesta (trae `traceId`), y los logs (consola, carpeta `logs/`, Seq, Application Insights). Buscar por `traceId` o correlation ID para ver todo lo que pasó en ese request.
3. **Stack trace**: leerlo buscando la primera línea que sea de MI código. La causa real suele estar en la `InnerException` (por ejemplo una `SqlException` dentro de una `DbUpdateException`).
4. **Breakpoints**: F9 para poner, F5 para depurar, F10/F11 para avanzar, inspeccionar variables; breakpoint condicional; en Visual Studio `Ctrl+Alt+E` → marcar "Common Language Runtime Exceptions" para que pare donde se lanza la excepción.
5. **Configuración**: ¿qué ambiente corre? (`ASPNETCORE_ENVIRONMENT`); ¿se cargó `appsettings.{Ambiente}.json`?; las variables de entorno y user-secrets sobrescriben el JSON; ¿la clave existe y está bien escrita? (Options con `ValidateOnStart()` lo detecta al arrancar).
6. **Cadena de conexión**: servidor, base, usuario, `TrustServerCertificate`, puerto. Probarla en SSMS o `sqlcmd`. ¿El servicio de SQL está corriendo? ¿Firewall?
7. **Dependencias**: ¿la API externa responde? (curl a su health), timeouts, certificados, DNS; ¿todo está registrado en DI?; ¿se aplicaron las migraciones?; ¿versiones de paquetes coherentes?
8. **Aislar y probar**: escribir un test que reproduzca el bug, corregir la causa raíz y dejar el test como regresión. Agregar el log o la validación que hubiera hecho obvio el problema.

| Síntoma | Primero reviso |
|---|---|
| 500 sin detalle | logs, `UseExceptionHandler`, correr en Development |
| 404 en un endpoint que existe | `[Route]`, verbo HTTP, `MapControllers()`, puerto correcto |
| 401 / 403 | token presente y vigente, esquema, roles, orden `UseAuthentication` → `UseAuthorization` |
| Error de CORS en el navegador | origen exacto, `UseCors`, que la API no esté devolviendo 500 |
| Lento | log del SQL de EF con tiempos, N+1, índices, paginación |
| En local funciona y en el servidor no | configuración del ambiente, cadena de conexión, permisos, runtime instalado |
| Falla "a veces" | concurrencia, timeouts, datos particulares, caché |

### Una consulta lenta

1. **Ver el SQL real**: log de EF (`"Microsoft.EntityFrameworkCore.Database.Command": "Information"` en appsettings, o `optionsBuilder.LogTo(Console.WriteLine)`), `query.ToQueryString()`, Query Store o Extended Events.
2. **Medir antes de tocar nada**:

   ```sql
   SET STATISTICS IO, TIME ON;
   -- la consulta
   -- mirar en Mensajes: "logical reads" (lo más importante) y "CPU time / elapsed time"
   ```

3. **Plan de ejecución real** (SSMS: `Ctrl+M` y ejecutar): buscar Table Scan o Clustered Index Scan sobre tablas grandes, Key Lookup, operadores con mayor % de costo, filas estimadas muy distintas a las reales, warnings (conversión implícita, spill a tempdb) y la sugerencia verde de índice faltante.
4. **Arreglar**:
   - Índice en las columnas del `WHERE` / `JOIN` / `ORDER BY`, con `INCLUDE` de las columnas del `SELECT` para cubrir la consulta.
   - Consultas SARGables: nada de funciones sobre la columna. `WHERE YEAR(Fecha) = 2024` → `WHERE Fecha >= '2024-01-01' AND Fecha < '2025-01-01'`.
   - No `SELECT *`; traer solo lo necesario. Paginar con `OFFSET ... FETCH`.
   - Evitar N+1 (una consulta por cada fila) y cursores: operaciones por conjuntos.
   - Tipos iguales en parámetros y columnas (`nvarchar` vs `varchar` provoca conversión implícita).
   - Estadísticas al día: `UPDATE STATISTICS dbo.Transacciones;`
5. **Volver a medir** y comparar lecturas lógicas y tiempo.

```sql
-- Top 10 consultas que más leen (desde que arrancó el servidor)
SELECT TOP 10
    qs.total_logical_reads / qs.execution_count AS lecturas_promedio,
    qs.execution_count,
    SUBSTRING(st.text, (qs.statement_start_offset / 2) + 1, 200) AS consulta
FROM sys.dm_exec_query_stats qs
CROSS APPLY sys.dm_exec_sql_text(qs.sql_handle) st
ORDER BY lecturas_promedio DESC;

-- Índices que SQL Server cree que faltan (revisarlos, no crearlos a ciegas)
SELECT d.statement AS tabla, d.equality_columns, d.inequality_columns, d.included_columns, s.avg_user_impact
FROM sys.dm_db_missing_index_details d
JOIN sys.dm_db_missing_index_groups g ON g.index_handle = d.index_handle
JOIN sys.dm_db_missing_index_group_stats s ON s.group_handle = g.index_group_handle
ORDER BY s.avg_user_impact DESC;
```

---

## 14. MILLA EXTRA EN UNA PRUEBA TÉCNICA

Primero que funcione lo que piden. Si sobra tiempo, en este orden (de más a menos impacto):

1. **Tests** de la lógica principal: el caso feliz y 2-3 errores (saldo insuficiente, no existe, dato inválido). Uno de integración con `WebApplicationFactory` si da tiempo.
2. **README con decisiones**: cómo correrlo, supuestos, decisiones de diseño y qué haría con más tiempo (ver [README-PLANTILLA.md](../01-plantilla-base/README-PLANTILLA.md)).
3. **Manejo global de errores** con ProblemDetails (nada de stack traces al cliente).
4. **Validaciones** con mensajes claros (FluentValidation o DataAnnotations) y códigos HTTP correctos.
5. **Logs estructurados** en los puntos clave: `_logger.LogInformation("Transferencia {Id} de {Origen} a {Destino}", ...)`.
6. **Swagger documentado**:

   ```csharp
   /// <summary>Crea una cuenta.</summary>
   /// <response code="201">Cuenta creada.</response>
   /// <response code="400">Datos inválidos.</response>
   [HttpPost]
   [ProducesResponseType(typeof(CuentaDto), StatusCodes.Status201Created)]
   [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
   public async Task<ActionResult<CuentaDto>> Crear(CrearCuentaDto dto, CancellationToken ct) { ... }
   ```

   ```xml
   <!-- en el .csproj de la Api -->
   <GenerateDocumentationFile>true</GenerateDocumentationFile>
   <NoWarn>$(NoWarn);1591</NoWarn>
   ```

   ```csharp
   builder.Services.AddSwaggerGen(c =>
       c.IncludeXmlComments(Path.Combine(AppContext.BaseDirectory, $"{Assembly.GetExecutingAssembly().GetName().Name}.xml")));
   ```

7. **Paginación y filtros** en los listados.
8. **Health check**: `builder.Services.AddHealthChecks().AddDbContextCheck<AppDbContext>();` + `app.MapHealthChecks("/health");`
9. **Docker**: `Dockerfile` multi-stage + `docker-compose.yml` con SQL Server (ver [09-api-nivel-produccion](../09-api-nivel-produccion)).
10. **Commits pequeños** con mensajes claros: el evaluador ve cómo trabajo.

### Cómo explicar mis decisiones en voz alta

- Fórmula: **"Hice X porque Y. La alternativa era Z, pero la descarté porque W."**
- Antes de programar: *"Para confirmar: ¿el monto puede tener más de dos decimales? ¿Una cuenta puede transferirse a sí misma? Voy a asumir que no, lo dejo anotado en el README."*
- Arquitectura: *"Separé en capas para que la lógica de negocio no dependa de EF Core ni de ASP.NET; así la pruebo con tests unitarios sin base de datos."*
- Datos: *"Usé una transacción porque la transferencia tiene que ser todo o nada, y RowVersion para que dos retiros simultáneos no dejen el saldo mal."*
- HTTP: *"Devuelvo 409 y no 400 porque el dato es válido pero choca con el estado actual."*
- Tiempo: *"No me dio para X. Lo haría así: ... Preferí terminar bien Y y dejarlo probado."*
- Producción: *"Si esto fuera a producción agregaría autenticación, logs centralizados, health checks y migraciones en el pipeline."*
- Si no sé algo: *"No lo he usado, pero lo resolvería así: ... y lo confirmaría en la documentación."* Nunca inventar.
