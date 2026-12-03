// PARA USAR ESTE ARCHIVO
// Qué hace: corre cada caso de Casos.cs contra la base BancoOptimizacion (SQL Server) y muestra una tabla con
//           tiempo, cantidad de comandos SQL, filas devueltas y memoria asignada. Al final imprime el SQL que genera
//           EF Core para las consultas optimizadas (ToQueryString).
// Dónde va: OptimizacionEf/
// Depende de: la base creada por sql/01-crear-base-y-tablas.sql y llena con sql/02-generar-datos.sql.
// Correr: dotnet run --project OptimizacionEf -c Release            (o con la cadena como argumento)

using System.Diagnostics;
using Microsoft.EntityFrameworkCore;
using OptimizacionEf;
using OptimizacionEf.Modelo;

// CAMBIA AQUÍ: la cadena de conexión (o pásala como primer argumento).
var cadena = args.Length > 0
    ? args[0]
    : @"Server=(localdb)\MSSQLLocalDB;Database=BancoOptimizacion;Trusted_Connection=True;TrustServerCertificate=True";

var contador = new ContadorDeComandos();
var opciones = new DbContextOptionsBuilder<BancoContext>()
    .UseSqlServer(cadena)
    .AddInterceptors(contador)
    .Options;

BancoContext NuevoContexto() => new(opciones);

// SIN ESTO NO FUNCIONA: EF no crea esta base; la crean los scripts. Si falta: "Cannot open database BancoOptimizacion".
await using (var db = NuevoContexto())
{
    if (!await db.Database.CanConnectAsync() || !await db.Clientes.AnyAsync())
    {
        Console.WriteLine("No encuentro datos en BancoOptimizacion. Corre primero sql/01-crear-base-y-tablas.sql y sql/02-generar-datos.sql.");
        return 1;
    }
}

var mediciones = new List<Medicion>();

// Corre la consulta una vez para "calentar" (EF compila la consulta, SQL Server cachea el plan y las páginas)
// y mide la segunda corrida, cada una con un DbContext nuevo, como en una petición web.
async Task Medir(string caso, string variante, Func<BancoContext, Task<int>> consulta)
{
    await using (var db = NuevoContexto())
        await consulta(db);

    contador.Reiniciar();
    var memoriaAntes = GC.GetTotalAllocatedBytes(precise: true);
    var reloj = Stopwatch.StartNew();

    int filas;
    await using (var db = NuevoContexto())
        filas = await consulta(db);

    reloj.Stop();
    var memoriaMb = (GC.GetTotalAllocatedBytes(precise: true) - memoriaAntes) / 1024d / 1024d;
    mediciones.Add(new Medicion(caso, variante, reloj.ElapsedMilliseconds, contador.Comandos, filas, memoriaMb));
    Console.WriteLine($"  listo: {caso} - {variante}");
}

// Para los casos que modifican datos: todo dentro de una transacción que se revierte, así el demo se puede repetir.
async Task<int> Revertido(BancoContext db, Func<BancoContext, Task<int>> cambio)
{
    await using var transaccion = await db.Database.BeginTransactionAsync();
    var filas = await cambio(db);
    await transaccion.RollbackAsync();
    return filas;
}

Console.WriteLine("Midiendo (cada caso corre dos veces, se mide la segunda)...");

await Medir("1. N+1 (500 clientes)", "LENTA: consulta por cliente en un foreach", async db => (await Casos.NMasUnoLenta(db, 500)).Count);
await Medir("1. N+1 (500 clientes)", "Include (un JOIN, entidades completas)", async db => (await Casos.NMasUnoInclude(db, 500)).Count);
await Medir("1. N+1 (500 clientes)", "OPTIMIZADA: Select con Count y Sum en SQL", async db => (await Casos.NMasUnoProyeccion(db, 500)).Count);

await Medir("2. Leer 50,000 movimientos", "LENTA: con tracking", async db => (await Casos.LeerConTracking(db, 5000)).Count);
await Medir("2. Leer 50,000 movimientos", "AsNoTracking", async db => (await Casos.LeerSinTracking(db, 5000)).Count);
await Medir("2. Leer 50,000 movimientos", "OPTIMIZADA: Select solo 4 columnas", async db => (await Casos.LeerSoloColumnas(db, 5000)).Count);

await Medir("3. Página 50 de clientes", "LENTA: ToList() y Skip/Take en memoria", async db => (await Casos.PaginarEnMemoria(db, 50, 20)).Count);
await Medir("3. Página 50 de clientes", "OPTIMIZADA: Skip/Take en SQL (OFFSET/FETCH)", async db => (await Casos.PaginarEnBd(db, 50, 20)).Count);

await Medir("4. Buscar cuenta por número", "LENTA: ToList() antes del Where", async db => await Casos.FiltrarEnMemoria(db, "1000067890") is null ? 0 : 1);
await Medir("4. Buscar cuenta por número", "OPTIMIZADA: Where en SQL", async db => await Casos.FiltrarEnBd(db, "1000067890") is null ? 0 : 1);

await Medir("5. 2,000 cuentas + 2 colecciones", "LENTA: una consulta (producto cartesiano)", async db => (await Casos.DosColeccionesUnaConsulta(db, 2000)).Count);
await Medir("5. 2,000 cuentas + 2 colecciones", "OPTIMIZADA: AsSplitQuery", async db => (await Casos.DosColeccionesDividida(db, 2000)).Count);

await Medir("6. Comisión a 8,000 cuentas", "LENTA: cargar + SaveChanges", db => Revertido(db, d => Casos.ComisionCargandoEntidades(d, 20000)));
await Medir("6. Comisión a 8,000 cuentas", "OPTIMIZADA: ExecuteUpdate", db => Revertido(db, d => Casos.ComisionConExecuteUpdate(d, 20000)));

var limite = new DateTime(2024, 12, 2);
await Medir("7. Borrar movimientos del 1er día", "LENTA: cargar + RemoveRange", db => Revertido(db, d => Casos.BorrarCargandoEntidades(d, limite)));
await Medir("7. Borrar movimientos del 1er día", "OPTIMIZADA: ExecuteDelete", db => Revertido(db, d => Casos.BorrarConExecuteDelete(d, limite)));

Console.WriteLine();
Console.WriteLine($"{"Caso",-34} {"Variante",-44} {"ms",7} {"Comandos",9} {"Filas",8} {"MB",8}");
Console.WriteLine(new string('-', 115));
foreach (var m in mediciones)
    Console.WriteLine($"{m.Caso,-34} {m.Variante,-44} {m.Milisegundos,7} {m.Comandos,9} {m.Filas,8} {m.MemoriaMb,8:N1}");

await using (var db = NuevoContexto())
{
    Console.WriteLine();
    Console.WriteLine($"Caso 5: filas que manda SQL Server con la consulta única: {await Casos.FilasDelProductoCartesiano(db, 2000):N0}");

    // ToQueryString: el SQL exacto que va a mandar EF, sin ejecutarlo. Lo primero que miro cuando una consulta va lenta.
    Console.WriteLine();
    Console.WriteLine("SQL de la proyección del caso 1 (ToQueryString):");
    Console.WriteLine(db.Clientes.OrderBy(c => c.ClienteId).Take(500)
        .Select(c => new ResumenCliente(c.ClienteId, c.Nombre, c.Cuentas.Count, c.Cuentas.Sum(x => x.Saldo)))
        .ToQueryString());

    Console.WriteLine();
    Console.WriteLine("SQL de la página del caso 3:");
    Console.WriteLine(Casos.ConsultaPagina(db, 50, 20).ToQueryString());
}

return 0;

record Medicion(string Caso, string Variante, long Milisegundos, int Comandos, int Filas, double MemoriaMb);
