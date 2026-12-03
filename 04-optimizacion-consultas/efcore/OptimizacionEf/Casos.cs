// PARA USAR ESTE ARCHIVO
// Qué hace: cada caso de EF Core en dos (o tres) versiones: la LENTA tal como aparece en código real y la OPTIMIZADA.
//           Program.cs las mide contra SQL Server y los tests comprueban que las dos devuelven lo mismo.
// Dónde va: OptimizacionEf/
// Depende de: Modelo/BancoContext.cs
// Para copiar: toma solo la versión OPTIMIZADA y cambia la entidad y los campos.

using Microsoft.EntityFrameworkCore;
using OptimizacionEf.Modelo;

namespace OptimizacionEf;

public record ResumenCliente(int ClienteId, string Nombre, int Cuentas, decimal SaldoTotal);

public record MovimientoDto(long TransaccionId, DateTime Fecha, string Tipo, decimal Monto);

public record ClienteFila(int ClienteId, string Nombre, string Ciudad);

public static class Casos
{
    // ---------------------------------------------------------------------------------------------------------------
    // CASO 1: N+1. Listado de clientes con cuántas cuentas tienen y su saldo total.
    // ---------------------------------------------------------------------------------------------------------------

    // LENTA: 1 consulta para los clientes + 1 por CADA cliente para sus cuentas. Con 500 clientes = 501 viajes.
    // (Con lazy loading pasa lo mismo sin que se vea en el código: cada c.Cuentas dispara una consulta.)
    public static async Task<List<ResumenCliente>> NMasUnoLenta(BancoContext db, int cantidad)
    {
        var clientes = await db.Clientes.OrderBy(c => c.ClienteId).Take(cantidad).ToListAsync();
        var resultado = new List<ResumenCliente>();

        foreach (var cliente in clientes)
        {
            var cuentas = await db.Cuentas.Where(c => c.ClienteId == cliente.ClienteId).ToListAsync();
            resultado.Add(new ResumenCliente(cliente.ClienteId, cliente.Nombre, cuentas.Count, cuentas.Sum(c => c.Saldo)));
        }

        return resultado;
    }

    // MEJOR: Include trae clientes y cuentas en UNA consulta (LEFT JOIN), pero con todas las columnas de las dos tablas.
    public static async Task<List<ResumenCliente>> NMasUnoInclude(BancoContext db, int cantidad)
    {
        var clientes = await db.Clientes
            .AsNoTracking()
            .Include(c => c.Cuentas)
            .OrderBy(c => c.ClienteId)
            .Take(cantidad)
            .ToListAsync();

        return clientes
            .Select(c => new ResumenCliente(c.ClienteId, c.Nombre, c.Cuentas.Count, c.Cuentas.Sum(x => x.Saldo)))
            .ToList();
    }

    // OPTIMIZADA: proyección con Select. Una consulta, solo las columnas que se usan, y el COUNT/SUM los hace SQL.
    // Las proyecciones nunca se rastrean: no hace falta AsNoTracking.
    public static Task<List<ResumenCliente>> NMasUnoProyeccion(BancoContext db, int cantidad) =>
        db.Clientes
            .OrderBy(c => c.ClienteId)
            .Take(cantidad)
            .Select(c => new ResumenCliente(c.ClienteId, c.Nombre, c.Cuentas.Count, c.Cuentas.Sum(x => x.Saldo)))
            .ToListAsync();

    // ---------------------------------------------------------------------------------------------------------------
    // CASO 2: AsNoTracking y solo las columnas necesarias. Leer los movimientos de varias cuentas para un reporte.
    // ---------------------------------------------------------------------------------------------------------------

    // LENTA: con tracking EF guarda una copia de cada entidad para detectar cambios. En una consulta de solo lectura
    // es memoria y CPU tiradas.
    public static Task<List<Transaccion>> LeerConTracking(BancoContext db, int hastaCuenta) =>
        db.Transacciones.Where(t => t.CuentaId <= hastaCuenta).ToListAsync();

    // MEJOR: AsNoTracking. Sigue trayendo todas las columnas (Descripcion es la más pesada).
    public static Task<List<Transaccion>> LeerSinTracking(BancoContext db, int hastaCuenta) =>
        db.Transacciones.AsNoTracking().Where(t => t.CuentaId <= hastaCuenta).ToListAsync();

    // OPTIMIZADA: Select a un DTO con las columnas que usa el reporte (y sin tracking, por ser proyección).
    public static Task<List<MovimientoDto>> LeerSoloColumnas(BancoContext db, int hastaCuenta) =>
        db.Transacciones
            .Where(t => t.CuentaId <= hastaCuenta)
            .Select(t => new MovimientoDto(t.TransaccionId, t.Fecha, t.Tipo, t.Monto))
            .ToListAsync();

    // ---------------------------------------------------------------------------------------------------------------
    // CASO 3: paginar en la base de datos. Pantalla de clientes ordenada por nombre, 20 por página.
    // ---------------------------------------------------------------------------------------------------------------

    // LENTA: el ToListAsync() trae los 50,000 clientes y el Skip/Take se hace en memoria.
    public static async Task<List<ClienteFila>> PaginarEnMemoria(BancoContext db, int pagina, int tamano)
    {
        var todos = await db.Clientes.AsNoTracking().OrderBy(c => c.Nombre).ThenBy(c => c.ClienteId).ToListAsync();

        return todos
            .Skip((pagina - 1) * tamano)
            .Take(tamano)
            .Select(c => new ClienteFila(c.ClienteId, c.Nombre, c.Ciudad))
            .ToList();
    }

    // OPTIMIZADA: Skip/Take ANTES de materializar -> OFFSET/FETCH en SQL. Viajan 20 filas.
    // OJO: el orden debe ser único (ClienteId desempata) o una fila puede salir en dos páginas.
    public static Task<List<ClienteFila>> PaginarEnBd(BancoContext db, int pagina, int tamano) =>
        ConsultaPagina(db, pagina, tamano).ToListAsync();

    public static IQueryable<ClienteFila> ConsultaPagina(BancoContext db, int pagina, int tamano) =>
        db.Clientes
            .OrderBy(c => c.Nombre)
            .ThenBy(c => c.ClienteId)
            .Skip((pagina - 1) * tamano)
            .Take(tamano)
            .Select(c => new ClienteFila(c.ClienteId, c.Nombre, c.Ciudad));

    // ---------------------------------------------------------------------------------------------------------------
    // CASO 4: ToList() antes del Where. Buscar una cuenta por número.
    // ---------------------------------------------------------------------------------------------------------------

    // LENTA: trae las 100,000 cuentas y filtra en C#. Lo mismo pasa con AsEnumerable() o con un repositorio
    // que devuelve IEnumerable<T> en vez de IQueryable<T>: todo lo que va después se ejecuta en memoria.
    public static async Task<Cuenta?> FiltrarEnMemoria(BancoContext db, string numero)
    {
        var cuentas = await db.Cuentas.AsNoTracking().ToListAsync();
        return cuentas.FirstOrDefault(c => c.NumeroCuenta == numero);
    }

    // OPTIMIZADA: el filtro va en la consulta -> WHERE en SQL (y usa el índice de NumeroCuenta).
    public static Task<Cuenta?> FiltrarEnBd(BancoContext db, string numero) =>
        db.Cuentas.AsNoTracking().FirstOrDefaultAsync(c => c.NumeroCuenta == numero);

    // ---------------------------------------------------------------------------------------------------------------
    // CASO 5: AsSplitQuery. Cuentas con sus transacciones enviadas Y recibidas (dos colecciones).
    // ---------------------------------------------------------------------------------------------------------------

    // LENTA: una sola consulta con dos LEFT JOIN a colecciones = producto cartesiano. Por cada cuenta viajan
    // enviadas x recibidas filas (10 x 7 = 70) en vez de 10 + 7, y las columnas de la cuenta se repiten en cada una.
    public static Task<List<Cuenta>> DosColeccionesUnaConsulta(BancoContext db, int hastaCuenta) =>
        db.Cuentas
            .AsNoTracking()
            .Where(c => c.CuentaId <= hastaCuenta)
            .Include(c => c.Transacciones)
            .Include(c => c.TransaccionesRecibidas)
            .AsSingleQuery()
            .ToListAsync();

    // OPTIMIZADA: AsSplitQuery manda 3 consultas (cuentas, enviadas, recibidas) sin repetir filas.
    // OJO: no es gratis: son más viajes y, sin transacción, los datos podrían cambiar entre una consulta y otra.
    // Úsalo cuando hay 2+ colecciones o una colección muy grande; con una colección chica, una sola consulta está bien.
    // Para todo el proyecto: o.UseSqlServer(cadena, s => s.UseQuerySplittingBehavior(QuerySplittingBehavior.SplitQuery)).
    public static Task<List<Cuenta>> DosColeccionesDividida(BancoContext db, int hastaCuenta) =>
        db.Cuentas
            .AsNoTracking()
            .Where(c => c.CuentaId <= hastaCuenta)
            .Include(c => c.Transacciones)
            .Include(c => c.TransaccionesRecibidas)
            .AsSplitQuery()
            .ToListAsync();

    // Cuántas filas manda SQL Server con la consulta única (para mostrarlo en el resultado).
    // OJO: SumAsync(c => c.Transacciones.Count * ...) falla en SQL Server ("Cannot perform an aggregate function on an
    // expression containing an aggregate or a subquery"): se traen los conteos y se suma en memoria (son 2,000 filas).
    public static async Task<int> FilasDelProductoCartesiano(BancoContext db, int hastaCuenta)
    {
        var conteos = await db.Cuentas
            .Where(c => c.CuentaId <= hastaCuenta)
            .Select(c => new { Enviadas = c.Transacciones.Count, Recibidas = c.TransaccionesRecibidas.Count })
            .ToListAsync();

        return conteos.Sum(c => Math.Max(1, c.Enviadas) * Math.Max(1, c.Recibidas));
    }

    // ---------------------------------------------------------------------------------------------------------------
    // CASO 6: ExecuteUpdate / ExecuteDelete. Cobrar la comisión de mantenimiento y borrar movimientos viejos.
    // ---------------------------------------------------------------------------------------------------------------

    public const decimal ComisionMantenimiento = 50m;

    // LENTA: trae cada cuenta a memoria, la cambia y SaveChanges manda un UPDATE por fila (en lotes de 42).
    public static async Task<int> ComisionCargandoEntidades(BancoContext db, int hastaCuenta)
    {
        var cuentas = await db.Cuentas.Where(c => c.Tipo == "CORRIENTE" && c.CuentaId <= hastaCuenta).ToListAsync();

        foreach (var cuenta in cuentas)
            cuenta.Saldo -= ComisionMantenimiento;

        await db.SaveChangesAsync();
        return cuentas.Count;
    }

    // OPTIMIZADA: un solo UPDATE ... WHERE en la base de datos (EF Core 7+). No pasa por el ChangeTracker.
    // OJO: no ejecuta la lógica de SaveChanges (auditoría, eventos, interceptores de SaveChanges) y las entidades
    // que ya estén cargadas en el contexto no se enteran del cambio.
    public static Task<int> ComisionConExecuteUpdate(BancoContext db, int hastaCuenta) =>
        db.Cuentas
            .Where(c => c.Tipo == "CORRIENTE" && c.CuentaId <= hastaCuenta)
            .ExecuteUpdateAsync(s => s.SetProperty(c => c.Saldo, c => c.Saldo - ComisionMantenimiento));

    // LENTA: trae las filas para poder borrarlas, y un DELETE por fila.
    public static async Task<int> BorrarCargandoEntidades(BancoContext db, DateTime antesDe)
    {
        var viejas = await db.Transacciones.Where(t => t.Fecha < antesDe).ToListAsync();
        db.Transacciones.RemoveRange(viejas);
        await db.SaveChangesAsync();
        return viejas.Count;
    }

    // OPTIMIZADA: un solo DELETE ... WHERE.
    public static Task<int> BorrarConExecuteDelete(BancoContext db, DateTime antesDe) =>
        db.Transacciones.Where(t => t.Fecha < antesDe).ExecuteDeleteAsync();
}
