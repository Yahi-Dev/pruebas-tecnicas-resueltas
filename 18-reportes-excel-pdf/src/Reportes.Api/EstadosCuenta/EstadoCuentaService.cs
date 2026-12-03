// PARA USAR ESTE ARCHIVO
// Qué hace: arma el estado de cuenta de un período: saldo inicial, movimientos con saldo corrido y totales.
//           No sabe nada de Excel ni de PDF: devuelve un EstadoCuenta que cada formato dibuja a su manera.
// Dónde va: EstadosCuenta/
// Depende de: ICuentasRepositorio.
// Registrar: builder.Services.AddScoped<EstadoCuentaService>();

using Reportes.Api.Cuentas;

namespace Reportes.Api.EstadosCuenta;

public class EstadoCuentaService
{
    private readonly ICuentasRepositorio _repositorio;

    public EstadoCuentaService(ICuentasRepositorio repositorio)
    {
        _repositorio = repositorio;
    }

    // Devuelve null si la cuenta no existe (el controller responde 404). El rango ya viene validado por RangoFechas.
    public EstadoCuenta? Generar(int cuentaId, DateOnly desde, DateOnly hasta)
    {
        var cuenta = _repositorio.BuscarCuenta(cuentaId);
        if (cuenta is null)
            return null;

        // PASO 1: el período en UTC como intervalo [desde 00:00, día siguiente a hasta 00:00).
        // OJO: "< día siguiente" y no "<= hasta": con "<= 31/01 00:00" se pierden los movimientos del 31 después de medianoche.
        // CAMBIA AQUÍ: si el banco corta el día en hora local (UTC-4), convierte las dos fechas antes de consultar.
        var inicioUtc = desde.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var finUtc = hasta.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);

        // PASO 2: saldo inicial = saldo al empezar el período (no es el saldo de apertura de la cuenta).
        var saldoInicial = _repositorio.SaldoAntesDe(cuentaId, inicioUtc);

        // PASO 3: saldo corrido: cada fila parte del saldo de la anterior.
        var saldo = saldoInicial;
        var lineas = new List<LineaEstadoCuenta>();
        foreach (var movimiento in _repositorio.Movimientos(cuentaId, inicioUtc, finUtc))
        {
            saldo += movimiento.Efecto;
            lineas.Add(new LineaEstadoCuenta(
                movimiento.FechaUtc,
                movimiento.Descripcion,
                movimiento.Referencia,
                Debito: movimiento.Tipo == TipoMovimiento.Debito ? movimiento.Monto : 0m,
                Credito: movimiento.Tipo == TipoMovimiento.Credito ? movimiento.Monto : 0m,
                Saldo: saldo));
        }

        // PASO 4: totales. Siempre se cumple: saldo final = saldo inicial - débitos + créditos.
        return new EstadoCuenta(
            cuenta.Numero,
            cuenta.Titular,
            cuenta.Tipo,
            cuenta.Moneda,
            desde,
            hasta,
            saldoInicial,
            lineas,
            TotalDebitos: lineas.Sum(l => l.Debito),
            TotalCreditos: lineas.Sum(l => l.Credito),
            SaldoFinal: saldo,
            GeneradoUtc: DateTime.UtcNow);
    }
}
