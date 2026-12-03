// PARA USAR ESTE ARCHIVO
// Qué hace: repositorio de cuentas y movimientos en listas en memoria (solo lectura, por eso sirve como Singleton).
// Dónde va: Cuentas/
// Depende de: ICuentasRepositorio y DatosEjemplo (los datos de la app); los tests le pasan sus propias listas.
// Registrar: builder.Services.AddSingleton<ICuentasRepositorio>(CuentasEnMemoria.ConDatosDeEjemplo());
// CAMBIA AQUÍ: con base de datos, una clase CuentasEf : ICuentasRepositorio (Scoped) con las mismas consultas:
//   BuscarCuenta   -> db.Cuentas.AsNoTracking().FirstOrDefault(c => c.Id == id)
//   SaldoAntesDe   -> cuenta.SaldoApertura + db.Movimientos.Where(m => m.CuentaId == id && m.FechaUtc < fecha)
//                                                          .Sum(m => m.Tipo == TipoMovimiento.Credito ? m.Monto : -m.Monto)
//   Movimientos    -> db.Movimientos.Where(m => m.CuentaId == id && m.FechaUtc >= desde && m.FechaUtc < hasta)
//                                   .OrderBy(m => m.FechaUtc).ThenBy(m => m.Id).ToList()

namespace Reportes.Api.Cuentas;

public class CuentasEnMemoria : ICuentasRepositorio
{
    private readonly IReadOnlyList<Cuenta> _cuentas;
    private readonly IReadOnlyList<Movimiento> _movimientos;

    // OJO: se registra con la instancia ya creada (ConDatosDeEjemplo). Con AddSingleton<ICuentasRepositorio, CuentasEnMemoria>()
    //      el contenedor tendría que crear estas listas y la app no arranca (Unable to resolve service for type ...).
    public CuentasEnMemoria(IReadOnlyList<Cuenta> cuentas, IReadOnlyList<Movimiento> movimientos)
    {
        _cuentas = cuentas;
        _movimientos = movimientos;
    }

    public static CuentasEnMemoria ConDatosDeEjemplo() => new(DatosEjemplo.Cuentas(), DatosEjemplo.Movimientos());

    public IReadOnlyList<Cuenta> ListarCuentas() => _cuentas;

    public Cuenta? BuscarCuenta(int id) => _cuentas.FirstOrDefault(c => c.Id == id);

    public decimal SaldoAntesDe(int cuentaId, DateTime fechaUtc)
    {
        var cuenta = BuscarCuenta(cuentaId);
        if (cuenta is null)
            return 0m;

        return cuenta.SaldoApertura + _movimientos
            .Where(m => m.CuentaId == cuentaId && m.FechaUtc < fechaUtc)
            .Sum(m => m.Efecto);
    }

    public IReadOnlyList<Movimiento> Movimientos(int cuentaId, DateTime desdeUtc, DateTime hastaUtc) =>
        _movimientos
            .Where(m => m.CuentaId == cuentaId && m.FechaUtc >= desdeUtc && m.FechaUtc < hastaUtc)
            .OrderBy(m => m.FechaUtc).ThenBy(m => m.Id)
            .ToList();
}
