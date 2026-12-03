// PARA USAR ESTE ARCHIVO
// Qué hace: 20 ejercicios de LINQ resueltos sobre clientes, cuentas y transacciones, del más simple al más
//           completo. Cada uno dice el operador, el resultado con DatosDePrueba y, cuando existe, la consulta
//           equivalente de 10-sql-consultas/03-consultas.sql (mismos datos, mismo resultado).
// Dónde va: cualquier proyecto; solo necesita System.Linq (viene con ImplicitUsings).
// Depende de: Datos/Modelos.cs.
// VA CONECTADO CON: Program.cs (imprime cada resultado) y tests/LinqEjercicios.Tests/EjerciciosTests.cs.
// OJO: todos reciben las listas por parámetro: sirven igual con datos de una API o de EF Core (con IQueryable
//      algunas cosas cambian; ver README).

using LinqEjercicios.Datos;

namespace LinqEjercicios;

public static class Ejercicios
{
    // 1. Where: cuentas con saldo mayor a un monto.  SQL: WHERE Saldo > @monto
    // Resultado con 50,000: 1000000002, 1000000005 y 1000000011.
    public static List<Cuenta> CuentasConSaldoMayorA(IEnumerable<Cuenta> cuentas, decimal monto) =>
        cuentas.Where(c => c.Saldo > monto).ToList();

    // 2. Select (proyección): nombre y email de cada cliente, con un texto cuando no tiene.
    // Resultado: 12 contactos; Pedro Almonte sale con "(sin email)".
    public static List<Contacto> Contactos(IEnumerable<Cliente> clientes) =>
        clientes.Select(c => new Contacto(c.Nombre, c.Email ?? "(sin email)")).ToList();

    // 3. OrderBy + ThenBy: clientes por provincia y, dentro de cada una, por nombre.  SQL: ORDER BY Provincia, Nombre
    // Resultado: empieza con los 5 de Distrito Nacional (Ana María Martínez, Ana Martínez, Carmen Peña...).
    // OJO: ThenBy y no otro OrderBy: un segundo OrderBy reordena todo y pierde el primer orden.
    // OJO: con texto, OrderBy compara según la cultura: la "í" cuenta como "i" y "Ana María" va antes que "Ana Martínez".
    //      Con OrderBy(c => c.Nombre, StringComparer.Ordinal) compara códigos de carácter y saldría al revés.
    public static List<Cliente> ClientesPorProvinciaYNombre(IEnumerable<Cliente> clientes) =>
        clientes.OrderBy(c => c.Provincia).ThenBy(c => c.Nombre).ToList();

    // 4. FirstOrDefault: buscar un cliente por cédula; null si no existe.
    // OJO: First lanza "Sequence contains no elements" si no hay; Single lanza también si hay más de uno
    //      (úsalo cuando que haya dos sea un error, por ejemplo con una cédula, que debe ser única).
    public static Cliente? BuscarPorCedula(IEnumerable<Cliente> clientes, string cedula) =>
        clientes.FirstOrDefault(c => c.Cedula == cedula);

    // 5. Any y All: ¿algún cliente sin email? ¿todas las cuentas tienen saldo no negativo?
    // Resultado: true y true. Any se detiene en el primero que cumple; All en el primero que no cumple.
    // OJO: All sobre una lista vacía devuelve true.
    public static (bool AlgunoSinEmail, bool TodasConSaldoNoNegativo) Verificaciones(
        IEnumerable<Cliente> clientes, IEnumerable<Cuenta> cuentas) =>
        (clientes.Any(c => c.Email is null), cuentas.All(c => c.Saldo >= 0));

    // 6. Count con condición: cuentas de ahorro activas.  SQL: SELECT COUNT(*) ... WHERE
    // Resultado: 9 (hay 11 de ahorro; una está inactiva y otra cerrada).
    public static int ContarAhorroActivas(IEnumerable<Cuenta> cuentas) =>
        cuentas.Count(c => c.Tipo == TipoCuenta.Ahorro && c.Estado == EstadoCuenta.Activa);

    // 7. Sum, Average, Max, Min y MaxBy sobre las cuentas en pesos.
    // Resultado: total 587,500.00; promedio 45,192.31 (el de la consulta 10); máximo 190,000.00; mínimo 0.00;
    // la de mayor saldo, 1000000011.
    // OJO: Average, Max y Min lanzan "Sequence contains no elements" con una lista vacía (Sum devuelve 0).
    //      MaxBy (.NET 6+) devuelve el elemento completo; Max solo el valor.
    public static EstadisticasSaldo EstadisticasEnPesos(IEnumerable<Cuenta> cuentas)
    {
        var enPesos = cuentas.Where(c => c.Moneda == "DOP").ToList();   // ToList: se recorre 5 veces, se filtra una
        return new EstadisticasSaldo(
            enPesos.Sum(c => c.Saldo),
            Math.Round(enPesos.Average(c => c.Saldo), 2),
            enPesos.Max(c => c.Saldo),
            enPesos.Min(c => c.Saldo),
            enPesos.MaxBy(c => c.Saldo)!.Numero);
    }

    // 8. GroupBy: cantidad de cuentas y saldo total por tipo (solo pesos).  SQL: GROUP BY Tipo
    // Resultado: Ahorro 10 cuentas, 155,000.00; Corriente 3 cuentas, 432,500.00.
    public static List<ResumenPorTipo> ResumenPorTipo(IEnumerable<Cuenta> cuentas) =>
        cuentas.Where(c => c.Moneda == "DOP")
               .GroupBy(c => c.Tipo)
               .Select(g => new ResumenPorTipo(g.Key, g.Count(), g.Sum(c => c.Saldo)))
               .OrderBy(r => r.Tipo)
               .ToList();

    // 9. GroupBy + Where sobre el grupo (el HAVING de SQL): clientes con más de una cuenta.  SQL: consulta 6
    // Resultado: Ana Martínez 3, Carmen Peña 2, María Gómez 2.
    public static List<NombreYCantidad> ClientesConMasDeUnaCuenta(IEnumerable<Cliente> clientes, IEnumerable<Cuenta> cuentas) =>
        cuentas.GroupBy(c => c.ClienteId)
               .Where(g => g.Count() > 1)
               .Join(clientes, g => g.Key, cl => cl.Id, (g, cl) => new NombreYCantidad(cl.Nombre, g.Count()))
               .OrderByDescending(r => r.Cantidad).ThenBy(r => r.Nombre)
               .ToList();

    // 10. Join (INNER JOIN de dos niveles): cada transacción con su número de cuenta y el nombre del cliente.
    // Resultado: 46 filas; la transacción 11 (250,000) es de Rosa Castillo.
    // Aquí en sintaxis de consulta, que se lee como SQL; abajo está la misma con métodos.
    public static List<TransaccionConCliente> TransaccionesConCliente(
        IEnumerable<Transaccion> transacciones, IEnumerable<Cuenta> cuentas, IEnumerable<Cliente> clientes) =>
        (from t in transacciones
         join cu in cuentas on t.CuentaId equals cu.Id
         join cl in clientes on cu.ClienteId equals cl.Id
         orderby t.Id
         select new TransaccionConCliente(t.Id, cl.Nombre, cu.Numero, t.Tipo, t.Monto)).ToList();
    // Con métodos:
    //   transacciones.Join(cuentas, t => t.CuentaId, cu => cu.Id, (t, cu) => new { t, cu })
    //                .Join(clientes, x => x.cu.ClienteId, cl => cl.Id, (x, cl) => new TransaccionConCliente(...))

    // 11. GroupJoin (LEFT JOIN): todos los clientes con su cantidad de cuentas, incluidos los que no tienen.
    // Resultado: 12 filas; Rafael Díaz con 0. Un Join normal lo dejaría fuera.  SQL: consulta 3 (allá cuenta solo las activas)
    public static List<NombreYCantidad> CuentasPorCliente(IEnumerable<Cliente> clientes, IEnumerable<Cuenta> cuentas) =>
        clientes.GroupJoin(cuentas, cl => cl.Id, cu => cu.ClienteId, (cl, suyas) => new NombreYCantidad(cl.Nombre, suyas.Count()))
                .OrderByDescending(r => r.Cantidad).ThenBy(r => r.Nombre)
                .ToList();
    // Otra forma de LEFT JOIN que devuelve filas (no grupos): from cl in clientes
    //   join cu in cuentas on cl.Id equals cu.ClienteId into g from cu in g.DefaultIfEmpty() select ...

    // 12. SelectMany: aplanar "clientes de una provincia → sus cuentas" en una sola lista.  SQL: consulta 13
    // Resultado con "Santiago": 1000000004 (Luis), 1000000008 y 1000000009 (María), 1000000012 (Juan).
    // Select daría una lista de listas; SelectMany las une en una.
    public static List<string> CuentasDeProvincia(IEnumerable<Cliente> clientes, IEnumerable<Cuenta> cuentas, string provincia) =>
        clientes.Where(cl => cl.Provincia == provincia)
                .SelectMany(cl => cuentas.Where(cu => cu.ClienteId == cl.Id), (cl, cu) => cu.Numero)
                .Order()
                .ToList();

    // 13. Distinct: provincias donde hay clientes, ordenadas.  SQL: SELECT DISTINCT
    // Resultado: Distrito Nacional, La Altagracia, La Romana, Santiago.
    // OJO: Distinct sobre objetos compara referencias (salvo records, que comparan valores). Para "uno por cada X"
    //      usa DistinctBy(c => c.Email) (.NET 6+).
    public static List<string> ProvinciasDistintas(IEnumerable<Cliente> clientes) =>
        clientes.Select(c => c.Provincia).Distinct().Order().ToList();

    // 14. Skip + Take: página N de transacciones, de la más reciente a la más antigua.  SQL: consulta 30
    // Resultado: página 2 de 5 = transacciones 41, 40, 39, 38 y 37.
    // OJO: siempre ordenar antes de paginar, con un desempate único (el Id); sin orden las páginas repiten filas.
    public static List<Transaccion> Paginar(IEnumerable<Transaccion> transacciones, int pagina, int tamanoPagina) =>
        transacciones.OrderByDescending(t => t.Fecha).ThenByDescending(t => t.Id)
                     .Skip((pagina - 1) * tamanoPagina)
                     .Take(tamanoPagina)
                     .ToList();

    // 15. Top 3 clientes con más saldo en pesos.  SQL: consulta 23
    // Resultado: Rosa Castillo 190,000.00; Carmen Peña 183,000.00; Ana Martínez 101,500.00.
    public static List<NombreYMonto> Top3ClientesPorSaldo(IEnumerable<Cliente> clientes, IEnumerable<Cuenta> cuentas) =>
        cuentas.Where(c => c.Moneda == "DOP")
               .GroupBy(c => c.ClienteId)
               .Select(g => new { ClienteId = g.Key, Total = g.Sum(c => c.Saldo) })
               .OrderByDescending(x => x.Total)
               .Take(3)
               .Join(clientes, x => x.ClienteId, cl => cl.Id, (x, cl) => new NombreYMonto(cl.Nombre, x.Total))
               .ToList();

    // 16. Total depositado por mes (agrupar por año y mes con una clave compuesta).  SQL: consulta 7
    // Resultado: 2026-01 → 14 depósitos, 542,000.00; 2026-02 → 6, 135,000.00; 2026-03 → 4, 86,500.00.
    // OJO: igual que la consulta 7, suma juntos los depósitos en pesos y en dólares (enero trae 6,500 USD). Para
    //      separarlos, une con las cuentas y agrupa también por la moneda: new { t.Fecha.Year, t.Fecha.Month, cu.Moneda }.
    public static List<TotalMensual> DepositadoPorMes(IEnumerable<Transaccion> transacciones) =>
        transacciones.Where(t => t.Tipo == TipoTransaccion.Deposito)
                     .GroupBy(t => new { t.Fecha.Year, t.Fecha.Month })   // clave compuesta: tipo anónimo
                     .Select(g => new TotalMensual(new DateOnly(g.Key.Year, g.Key.Month, 1), g.Count(), g.Sum(t => t.Monto)))
                     .OrderBy(r => r.Mes)
                     .ToList();

    // 17. Saldo acumulado de una cuenta, movimiento por movimiento.  SQL: consulta 17 (SUM OVER)
    // Resultado cuenta 1: 50,000 → 45,000 → 35,000 → 47,000 → 39,000 → 34,000.
    // SIN ESTO NO FUNCIONA: el ToList() del final. El Select cambia una variable de afuera; si la consulta
    // se recorriera dos veces (ejecución diferida), la segunda seguiría sumando sobre el resultado de la primera.
    public static List<SaldoAlMomento> SaldoAcumulado(IEnumerable<Transaccion> transacciones, int cuentaId)
    {
        decimal saldo = 0;
        return transacciones.Where(t => t.CuentaId == cuentaId)
                            .OrderBy(t => t.Fecha).ThenBy(t => t.Id)
                            .Select(t => new SaldoAlMomento(t.Fecha, t.Tipo, t.Monto, saldo += t.MontoConSigno))
                            .ToList();
    }

    // 18. Duplicados: transacciones con la misma cuenta, tipo, monto y fecha.  SQL: consulta 24 (GROUP BY ... HAVING)
    // Resultado: un grupo, cuenta 4, depósito de 3,000.00 el 2026-01-28, transacciones 17 y 18.
    public static List<int[]> TransaccionesDuplicadas(IEnumerable<Transaccion> transacciones) =>
        transacciones.GroupBy(t => new { t.CuentaId, t.Tipo, t.Monto, t.Fecha })
                     .Where(g => g.Count() > 1)
                     .Select(g => g.Select(t => t.Id).ToArray())
                     .ToList();

    // 19. Except: clientes con cuentas que no tuvieron movimientos en un mes.  SQL: NOT EXISTS o EXCEPT
    // Resultado marzo 2026: 6 Pedro Almonte, 9 Yolanda Núñez y 11 Ana María Martínez.
    // Intersect daría los que están en las dos listas y Union los de cualquiera, sin repetir.
    public static List<int> ClientesSinMovimientosEn(IEnumerable<Cuenta> cuentas, IEnumerable<Transaccion> transacciones, int anio, int mes)
    {
        var cuentaACliente = cuentas.ToDictionary(c => c.Id, c => c.ClienteId);
        var conMovimiento = transacciones.Where(t => t.Fecha.Year == anio && t.Fecha.Month == mes)
                                         .Select(t => cuentaACliente[t.CuentaId]);
        return cuentas.Select(c => c.ClienteId).Except(conMovimiento).Order().ToList();   // Except ya quita repetidos
    }

    // 20. ToDictionary y ToLookup: búsquedas rápidas por clave después de cargar los datos una vez.
    // Diccionario número → saldo: ["1000000005"] = 175,000.00. Lookup cliente → cuentas: [1] tiene 3 y [10] tiene 0.
    // OJO: ToDictionary lanza "An item with the same key has already been added" si la clave se repite, y leer
    //      una clave que no existe lanza KeyNotFoundException. ToLookup acepta claves repetidas y una clave
    //      inexistente devuelve una lista vacía.
    public static Dictionary<string, decimal> SaldoPorNumero(IEnumerable<Cuenta> cuentas) =>
        cuentas.ToDictionary(c => c.Numero, c => c.Saldo);

    public static ILookup<int, Cuenta> CuentasPorClienteId(IEnumerable<Cuenta> cuentas) =>
        cuentas.ToLookup(c => c.ClienteId);
}

// Tipos de resultado de los ejercicios.
public record Contacto(string Nombre, string Email);
public record EstadisticasSaldo(decimal Total, decimal Promedio, decimal Maximo, decimal Minimo, string CuentaConMayorSaldo);
public record ResumenPorTipo(TipoCuenta Tipo, int Cantidad, decimal Total);
public record NombreYCantidad(string Nombre, int Cantidad);
public record NombreYMonto(string Nombre, decimal Monto);
public record TransaccionConCliente(int TransaccionId, string Cliente, string NumeroCuenta, TipoTransaccion Tipo, decimal Monto);
public record TotalMensual(DateOnly Mes, int Cantidad, decimal Total);
public record SaldoAlMomento(DateTime Fecha, TipoTransaccion Tipo, decimal Monto, decimal Saldo);
