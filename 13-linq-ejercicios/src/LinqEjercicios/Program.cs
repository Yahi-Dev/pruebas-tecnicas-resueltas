// PARA USAR ESTE ARCHIVO
// Qué hace: corre los 20 ejercicios con DatosDePrueba e imprime cada resultado, para verlos sin abrir los tests.
// Dónde va: raíz del proyecto de consola.
// Depende de: Ejercicios.cs y Datos/.

using System.Globalization;
using System.Text;
using LinqEjercicios;
using LinqEjercicios.Datos;

// SIN ESTO NO FUNCIONA bien en Windows: las tildes salen como "DÃ­az" en la consola.
Console.OutputEncoding = Encoding.UTF8;

var clientes = DatosDePrueba.Clientes;
var cuentas = DatosDePrueba.Cuentas;
var transacciones = DatosDePrueba.Transacciones;

Titulo("1. Where: cuentas con saldo mayor a 50,000");
Lista(Ejercicios.CuentasConSaldoMayorA(cuentas, 50_000m), c => $"{c.Numero}  {M(c.Saldo)}");

Titulo("2. Select: nombre y email de cada cliente");
Lista(Ejercicios.Contactos(clientes), c => $"{c.Nombre} <{c.Email}>");

Titulo("3. OrderBy + ThenBy: clientes por provincia y nombre");
Lista(Ejercicios.ClientesPorProvinciaYNombre(clientes), c => $"{c.Provincia,-18} {c.Nombre}");

Titulo("4. FirstOrDefault: buscar por cédula");
foreach (var cedula in new[] { "00100000007", "99999999999" })
    Console.WriteLine($"   {cedula} -> {Ejercicios.BuscarPorCedula(clientes, cedula)?.Nombre ?? "no existe"}");

Titulo("5. Any y All");
var (algunoSinEmail, todasNoNegativas) = Ejercicios.Verificaciones(clientes, cuentas);
Console.WriteLine($"   ¿Algún cliente sin email? {algunoSinEmail}. ¿Todas las cuentas con saldo >= 0? {todasNoNegativas}");

Titulo("6. Count: cuentas de ahorro activas");
Console.WriteLine($"   {Ejercicios.ContarAhorroActivas(cuentas)}");

Titulo("7. Sum, Average, Max, Min y MaxBy: cuentas en pesos");
var e = Ejercicios.EstadisticasEnPesos(cuentas);
Console.WriteLine($"   Total {M(e.Total)} | promedio {M(e.Promedio)} | máximo {M(e.Maximo)} | mínimo {M(e.Minimo)} | mayor saldo: {e.CuentaConMayorSaldo}");

Titulo("8. GroupBy: cuentas en pesos por tipo");
Lista(Ejercicios.ResumenPorTipo(cuentas), r => $"{r.Tipo,-10} {r.Cantidad,2} cuentas  {M(r.Total),12}");

Titulo("9. GroupBy + Where (el HAVING): clientes con más de una cuenta");
Lista(Ejercicios.ClientesConMasDeUnaCuenta(clientes, cuentas), r => $"{r.Nombre}: {r.Cantidad}");

Titulo("10. Join: transacciones con su cuenta y su cliente (las 3 primeras de 46)");
Lista(Ejercicios.TransaccionesConCliente(transacciones, cuentas, clientes).Take(3),
      t => $"#{t.TransaccionId} {t.Cliente}, cuenta {t.NumeroCuenta}, {t.Tipo} {M(t.Monto)}");

Titulo("11. GroupJoin (LEFT JOIN): cuentas por cliente, incluido el que no tiene");
Lista(Ejercicios.CuentasPorCliente(clientes, cuentas), r => $"{r.Nombre}: {r.Cantidad}");

Titulo("12. SelectMany: cuentas de los clientes de Santiago");
Console.WriteLine($"   {string.Join(", ", Ejercicios.CuentasDeProvincia(clientes, cuentas, "Santiago"))}");

Titulo("13. Distinct: provincias con clientes");
Console.WriteLine($"   {string.Join(", ", Ejercicios.ProvinciasDistintas(clientes))}");

Titulo("14. Skip + Take: página 2 de 5 transacciones, de la más reciente a la más antigua");
Lista(Ejercicios.Paginar(transacciones, pagina: 2, tamanoPagina: 5), t => $"#{t.Id} {t.Fecha:yyyy-MM-dd HH:mm} {t.Tipo} {M(t.Monto)}");

Titulo("15. Top 3 clientes con más saldo en pesos");
Lista(Ejercicios.Top3ClientesPorSaldo(clientes, cuentas), r => $"{r.Nombre}: {M(r.Monto)}");

Titulo("16. Total depositado por mes");
Lista(Ejercicios.DepositadoPorMes(transacciones), r => $"{r.Mes:yyyy-MM}: {r.Cantidad} depósitos, {M(r.Total)}");

Titulo("17. Saldo acumulado de la cuenta 1000000001");
Lista(Ejercicios.SaldoAcumulado(transacciones, cuentaId: 1), s => $"{s.Fecha:yyyy-MM-dd} {s.Tipo,-22} {M(s.Monto),10} -> {M(s.Saldo),10}");

Titulo("18. Transacciones duplicadas (mismos datos)");
Lista(Ejercicios.TransaccionesDuplicadas(transacciones), ids => $"Transacciones {string.Join(" y ", ids)}");

Titulo("19. Except: clientes con cuentas y sin movimientos en marzo de 2026");
Lista(Ejercicios.ClientesSinMovimientosEn(cuentas, transacciones, 2026, 3), id => $"{id} {clientes.Single(c => c.Id == id).Nombre}");

Titulo("20. ToDictionary y ToLookup");
var saldos = Ejercicios.SaldoPorNumero(cuentas);
var cuentasPorCliente = Ejercicios.CuentasPorClienteId(cuentas);
Console.WriteLine($"   Saldo de 1000000005: {M(saldos["1000000005"])}. Cuentas del cliente 1: {cuentasPorCliente[1].Count()}; del 10: {cuentasPorCliente[10].Count()}");

static string M(decimal monto) => monto.ToString("N2", CultureInfo.InvariantCulture);

static void Titulo(string texto) => Console.WriteLine($"{Environment.NewLine}{texto}");

static void Lista<T>(IEnumerable<T> elementos, Func<T, string> texto)
{
    foreach (var elemento in elementos)
        Console.WriteLine($"   {texto(elemento)}");
}
