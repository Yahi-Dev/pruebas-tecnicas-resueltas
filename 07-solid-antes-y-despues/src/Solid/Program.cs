// PARA USAR ESTE ARCHIVO
// Qué hace: demo en consola de los 5 principios: primero el "antes" (el problema) y luego el "después" (la solución).
// Dónde va: raíz del proyecto de consola (src/Solid/). Se corre con: dotnet run --project src/Solid
// Depende de: las 5 carpetas de principios y Microsoft.Extensions.Hosting (solo para la demo de D con DI).
// OJO: Antes y Despues tienen clases con el mismo nombre; por eso se usan alias (AntesS, DespuesS...).
//      Si se importan los dos namespaces con using normal, sale el error CS0104 (referencia ambigua).

using System.Text;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Solid.D.Despues; // TransferenciaService (después) y el método de extensión AddTransferencias()
using AntesD = Solid.D.Antes;
using AntesI = Solid.I.Antes;
using AntesL = Solid.L.Antes;
using AntesO = Solid.O.Antes;
using AntesS = Solid.S.Antes;
using DespuesI = Solid.I.Despues;
using DespuesL = Solid.L.Despues;
using DespuesO = Solid.O.Despues;
using DespuesS = Solid.S.Despues;

// OJO: sin esto las tildes salen como signos raros en la consola de Windows.
Console.OutputEncoding = Encoding.UTF8;
var fecha = new DateTime(2026, 11, 30, 0, 0, 0, DateTimeKind.Utc);

// PASO 1: S - Responsabilidad única
Titulo("S - Responsabilidad única");
Console.WriteLine("Antes: EstadoCuentaService calcula, formatea, guarda y envía (4 razones para cambiar).");
new AntesS.EstadoCuentaService().Generar("001-0001", "ana.perez@correo.com", 1_000m,
    new List<AntesS.Movimiento> { new(fecha, "Depósito nómina", 1_500m), new(fecha, "Pago tarjeta", -800m) });

Console.WriteLine("Después: calculador + formateador + notificador + repositorio; el servicio solo coordina.");
var estadoCuentaService = new DespuesS.EstadoCuentaService(
    new DespuesS.CalculadorEstadoCuenta(),
    new DespuesS.FormateadorEstadoCuentaTexto(),
    new DespuesS.CorreoEstadoCuentaNotificador(),
    new DespuesS.SqlEstadoCuentaRepository());
estadoCuentaService.Generar("001-0001", "ana.perez@correo.com", 1_000m,
    new List<DespuesS.Movimiento> { new(fecha, "Depósito nómina", 1_500m), new(fecha, "Pago tarjeta", -800m) });

// PASO 2: O - Abierto/cerrado
Titulo("O - Abierto/cerrado");
var comisionAntes = new AntesO.ComisionService();
var tiposAntes = new[] { AntesO.TipoCuenta.Ahorro, AntesO.TipoCuenta.Corriente, AntesO.TipoCuenta.Nomina };
Console.WriteLine("Antes (switch por tipo): " + string.Join(", ", tiposAntes.Select(t =>
    $"{t} = {comisionAntes.CalcularComisionMensual(new AntesO.Cuenta("001-0001", t, 3_000m)):N2}")));

var comisionDespues = new DespuesO.ComisionService(new DespuesO.ICalculadorComision[]
{
    new DespuesO.ComisionAhorro(), new DespuesO.ComisionCorriente(), new DespuesO.ComisionNomina()
});
var tiposDespues = new[] { "Ahorro", "Corriente", "Nomina" };
Console.WriteLine("Después (un calculador por tipo): " + string.Join(", ", tiposDespues.Select(t =>
    $"{t} = {comisionDespues.CalcularComisionMensual(new DespuesO.Cuenta("001-0001", t, 3_000m)):N2}")));
Console.WriteLine("    Tipo nuevo (ej. Empresarial): otra clase ICalculadorComision + una línea de registro. ComisionService no se toca.");

// PASO 3: L - Sustitución de Liskov
Titulo("L - Sustitución de Liskov");
var cuentasAntes = new List<AntesL.Cuenta>
{
    new AntesL.CuentaAhorro("AH-001", 1_000m),
    new AntesL.CuentaPlazoFijo("PF-001", 50_000m, fecha.AddYears(1)),
};
try
{
    new AntesL.CobroComisionService().CobrarComision(cuentasAntes, 50m);
}
catch (NotSupportedException ex)
{
    Console.WriteLine($"Antes: cobrar comisión a todas las cuentas explota -> NotSupportedException: {ex.Message}");
}

var cuentasDespues = new List<DespuesL.ICuentaConRetiro>
{
    new DespuesL.CuentaAhorro("AH-001", 1_000m),
    new DespuesL.CuentaCorriente("CC-001", 1_000m, limiteSobregiro: 500m),
};
new DespuesL.CobroComisionService().CobrarComision(cuentasDespues, 50m);
Console.WriteLine("Después: comisión cobrada -> " + string.Join(", ", cuentasDespues.Select(c => $"{c.Numero} = {c.Saldo:N2}")));
Console.WriteLine("    CuentaPlazoFijo no implementa ICuentaConRetiro: si se intenta meter en esa lista, no compila.");

// PASO 4: I - Segregación de interfaces
Titulo("I - Segregación de interfaces");
var saldos = new Dictionary<string, decimal> { ["001-0001"] = 3_000m };
AntesI.IServicioCuenta appAntes = new AntesI.AppConsultaService(saldos);
try
{
    appAntes.Retirar("001-0001", 100m);
}
catch (NotImplementedException ex)
{
    Console.WriteLine($"Antes: la app de consulta implementa 10 métodos; app.Retirar(...) compila y explota -> {ex.Message}");
}

var alerta = new DespuesI.AlertaSaldoBajoService(new DespuesI.AppConsultaService(saldos));
Console.WriteLine("Después: la app solo implementa IConsultaCuenta (2 métodos); app.Retirar(...) ni compila.");
Console.WriteLine($"    AlertaSaldoBajoService depende solo de IConsultaCuenta. ¿Saldo bajo (mínimo 5,000)? {(alerta.TieneSaldoBajo("001-0001", 5_000m) ? "Sí" : "No")}");

// PASO 5: D - Inversión de dependencias, con el contenedor de DI igual que en una Web API
Titulo("D - Inversión de dependencias");
Console.WriteLine("Antes: TransferenciaService hace new SqlCuentaRepository() y new SmtpNotificador() por dentro.");
new AntesD.TransferenciaService().Transferir("001-0001", "001-0002", 1_000m);

Console.WriteLine("Después: recibe ICuentaRepository e INotificador por constructor; el registro en DI decide cuáles.");
var builder = Host.CreateApplicationBuilder(args);
// SIN ESTO NO FUNCIONA: sin AddTransferencias(), GetRequiredService lanza "Unable to resolve service for type ...".
builder.Services.AddTransferencias();
using var host = builder.Build();
using (var scope = host.Services.CreateScope())
{
    var transferencias = scope.ServiceProvider.GetRequiredService<TransferenciaService>();
    transferencias.Transferir("001-0001", "001-0002", 1_000m);
}

static void Titulo(string texto) => Console.WriteLine($"{Environment.NewLine}=== {texto} ===");
