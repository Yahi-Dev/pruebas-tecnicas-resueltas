// PARA USAR ESTE ARCHIVO
// Qué hace: demo de consola. Registra todo en DI igual que una API y usa cada patrón con las cuentas de ejemplo.
// Correr: dotnet run --project src/Patrones
// En una API: PASO 1 y PASO 2 van igual en su Program.cs, y los servicios se inyectan en los controllers.

using System.Globalization;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Patrones;
using Patrones.Adapter;
using Patrones.Builder;
using Patrones.Datos;
using Patrones.Dominio;
using Patrones.Repositorio;
using Patrones.Servicios;
using Patrones.Singleton;
using Patrones.Specification;

// Para que los montos salgan como 1,234.56 en cualquier máquina.
CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;

// PASO 1: la base. SQLite en memoria: existe mientras la conexión esté abierta.
// CAMBIA AQUÍ: con SQL Server sería opciones.UseSqlServer(builder.Configuration.GetConnectionString("Banco")).
using var conexion = new SqliteConnection("DataSource=:memory:");
conexion.Open();

var builder = Host.CreateApplicationBuilder(args);
builder.Services.AddDbContext<AppDbContext>(opciones => opciones.UseSqlite(conexion));

// PASO 2: los patrones, cada uno con su ciclo de vida (ver Registro.cs).
builder.Services.AgregarPatrones();

builder.Logging.ClearProviders().AddProvider(new LogDeLaDemo());
builder.Logging.AddFilter("Microsoft", LogLevel.Warning);

using var host = builder.Build();

// PASO 3: las tablas y las cuentas de ejemplo.
using (var inicio = host.Services.CreateScope())
{
    var db = inicio.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.EnsureCreated();
    AppDbContext.Sembrar(db);
}

// SINGLETON: se pide al contenedor raíz, fuera de cualquier scope. Se carga una vez y la ven todas las peticiones.
host.Services.GetRequiredService<TasaDeCambio>().Actualizar(60.00m, DateOnly.FromDateTime(DateTime.UtcNow));

// Lo que sigue es lo que haría una petición: un scope con su propio DbContext.
using var peticion = host.Services.CreateScope();
var servicios = peticion.ServiceProvider;

Titulo("1. Strategy + Factory: comisiones del mes (Specification: solo las cuentas activas)");
foreach (var cobrada in await servicios.GetRequiredService<ComisionService>().CobrarComisionesDelMesAsync())
    Console.WriteLine($"   {cobrada.Numero}  {cobrada.Tipo,-9}  comisión {cobrada.Monto,8:N2}  saldo nuevo {cobrada.SaldoNuevo,10:N2}");

Titulo("2. Specification: reglas que se combinan y van a la base como WHERE");
var cuentas = servicios.GetRequiredService<ICuentaRepository>();
var ahorroBajoMinimo = new CuentaActivaSpec().And(new TipoCuentaSpec(TipoCuenta.Ahorro)).And(new SaldoMenorQueSpec(5_000m));
var sinMovimientos = new CuentaActivaSpec().And(new SinMovimientosDesdeSpec(DateTime.UtcNow.AddYears(-1)));
Console.WriteLine($"   Ahorro activas bajo el mínimo:     {Numeros(await cuentas.ListarAsync(ahorroBajoMinimo))}");
Console.WriteLine($"   Activas sin movimientos en un año: {Numeros(await cuentas.ListarAsync(sinMovimientos))}");
Console.WriteLine($"   Inactivas:                         {Numeros(await cuentas.ListarAsync(new CuentaActivaSpec().Not()))}");

Titulo("3. Unit of Work + Observer + Singleton: transferencias");
var transferencias = servicios.GetRequiredService<TransferenciaService>();
foreach (var (origen, destino, monto) in new[] { ("1000000003", "1000000002", 650_000m), ("1000000001", "1000000004", 1_000m), ("1000000004", "1000000001", 50_000m) })
{
    Console.WriteLine($"   {monto:N2} de {origen} a {destino}");
    try
    {
        var hecha = await transferencias.TransferirAsync(origen, destino, monto);
        Console.WriteLine($"   -> {hecha.Referencia}, saldo que queda en {origen}: {hecha.SaldoOrigen:N2}");
    }
    catch (InvalidOperationException ex)
    {
        Console.WriteLine($"   -> No se hizo: {ex.Message}");
    }
}

Titulo("4. Builder: estado de cuenta de noviembre");
var luis = await cuentas.ObtenerPorNumeroAsync("1000000002")
    ?? throw new InvalidOperationException("No está la cuenta 1000000002.");
var estado = new EstadoDeCuentaBuilder()
    .ParaCuenta(luis)
    .DelPeriodo(new DateOnly(2026, 11, 1), new DateOnly(2026, 11, 30))
    .ConSaldoInicial(25_000m)
    .ConMovimiento(new DateTime(2026, 11, 15, 9, 30, 0), "Depósito de nómina", 18_000m)
    .ConMovimiento(new DateTime(2026, 11, 5, 16, 10, 0), "Pago de tarjeta de crédito", -13_650m)
    .ConMovimiento(new DateTime(2026, 11, 20, 11, 0, 0), "Transferencia recibida", 3_000m)
    .ConComision(350m)
    .ConMensaje("Con un saldo de 50,000.00 o más no paga comisión de manejo.")
    .Construir();
Console.WriteLine($"   {estado.Titular}, cuenta {estado.NumeroCuenta}, del {estado.Desde:dd/MM/yyyy} al {estado.Hasta:dd/MM/yyyy}");
Console.WriteLine($"   {"Saldo inicial",-38} {estado.SaldoInicial,10:N2}");
foreach (var linea in estado.Lineas)
    Console.WriteLine($"   {linea.Fecha:dd/MM}  {linea.Descripcion,-30} {linea.Credito - linea.Debito,10:N2}  {linea.Balance,10:N2}");
Console.WriteLine($"   Créditos {estado.TotalCreditos:N2}, débitos {estado.TotalDebitos:N2}, saldo final {estado.SaldoFinal:N2}");
Console.WriteLine($"   {estado.Mensaje}");

Titulo("5. Adapter + Decorator: buró de crédito con caché");
var buro = servicios.GetRequiredService<IBuroCredito>();
foreach (var cedula in new[] { "402-1234567-8", "40212345678", "001-7654321-3" })
{
    var reporte = await buro.ConsultarAsync(cedula);
    Console.WriteLine(reporte is null
        ? $"   {cedula}: sin historial en el buró"
        : $"   {cedula}: puntaje {reporte.Puntaje}, riesgo {reporte.Riesgo}, deuda {reporte.DeudaTotal:N2}, {reporte.CuentasEnAtraso} cuentas en atraso");
}
Console.WriteLine("   (la segunda consulta salió de la caché: no hay log del adapter)");

static void Titulo(string texto)
{
    Console.WriteLine();
    Console.WriteLine(texto);
}

static string Numeros(IEnumerable<Cuenta> lista) => string.Join(", ", lista.Select(c => c.Numero));

// Log corto que escribe en el momento, en orden con los Console.WriteLine de la demo. En una API se deja el normal.
sealed class LogDeLaDemo : ILoggerProvider, ILogger
{
    public ILogger CreateLogger(string categoryName) => this;

    public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

    public bool IsEnabled(LogLevel logLevel) => logLevel >= LogLevel.Information;

    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
        Func<TState, Exception?, string> formatter) =>
        Console.WriteLine($"      log {logLevel}: {formatter(state, exception)}");

    public void Dispose()
    {
    }
}
