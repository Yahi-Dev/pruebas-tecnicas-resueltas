// PARA USAR ESTE ARCHIVO
// Qué hace: datos inventados para probar los reportes: 3 cuentas con movimientos de enero a noviembre de 2026.
// Dónde va: Cuentas/
// Depende de: Cuenta y Movimiento. Lo usa CuentasEnMemoria.ConDatosDeEjemplo().
// VA CONECTADO CON: EstadoCuentaApiTests, que espera los totales de la cuenta 1 en enero; si cambias los montos,
// cambia también los números de ese test.

namespace Reportes.Api.Cuentas;

public static class DatosEjemplo
{
    public static IReadOnlyList<Cuenta> Cuentas() =>
    [
        new() { Id = 1, Numero = "1001-0001", Titular = "Ana Pérez", Tipo = "Ahorros", Moneda = "DOP", SaldoApertura = 35_000m },
        new() { Id = 2, Numero = "1001-0002", Titular = "Comercial Santana SRL", Tipo = "Corriente", Moneda = "DOP", SaldoApertura = 150_000m },
        new() { Id = 3, Numero = "2002-0001", Titular = "Luis Gómez", Tipo = "Ahorros", Moneda = "USD", SaldoApertura = 1_200m }
    ];

    public static IReadOnlyList<Movimiento> Movimientos()
    {
        var lista = new List<Movimiento>();

        void Agregar(int cuentaId, int mes, int dia, string descripcion, string prefijo, TipoMovimiento tipo, decimal monto)
        {
            var id = lista.Count + 1;
            var diaReal = Math.Min(dia, DateTime.DaysInMonth(2026, mes)); // el "31" de febrero cae el 28
            lista.Add(new Movimiento
            {
                Id = id,
                CuentaId = cuentaId,
                FechaUtc = new DateTime(2026, mes, diaReal, 14, 0, 0, DateTimeKind.Utc),
                Descripcion = descripcion,
                Referencia = $"{prefijo}{id:D6}",
                Tipo = tipo,
                Monto = monto
            });
        }

        const TipoMovimiento debito = TipoMovimiento.Debito;
        const TipoMovimiento credito = TipoMovimiento.Credito;

        // CAMBIA AQUÍ: los movimientos de ejemplo (los montos cambian un poco cada mes para que no se repitan).
        for (var mes = 1; mes <= 11; mes++)
        {
            // Cuenta 1: persona con nómina quincenal.
            Agregar(1, mes, 1, "Pago de alquiler", "TRF", debito, 18_500m);
            Agregar(1, mes, 5, "Pago EDESUR", "PAG", debito, 2_350.75m + mes * 12.40m);
            Agregar(1, mes, 8, "Compra supermercado", "POS", debito, 4_120.30m + mes * 35.15m);
            Agregar(1, mes, 10, "Retiro cajero automático", "ATM", debito, 5_000m);
            Agregar(1, mes, 15, "Depósito de nómina", "NOM", credito, 32_500m);
            Agregar(1, mes, 20, "Pago tarjeta de crédito", "TRF", debito, 9_800m + mes * 50m);
            Agregar(1, mes, 31, "Depósito de nómina", "NOM", credito, 32_500m);
            Agregar(1, mes, 31, "Comisión por manejo de cuenta", "COM", debito, 150m);
            Agregar(1, mes, 31, "Intereses ganados", "INT", credito, 38.25m + mes * 1.10m);

            // Cuenta 2: empresa con cobros a clientes y pagos a suplidores.
            Agregar(2, mes, 2, "Cobro factura cliente", "DEP", credito, 85_000m + mes * 1_250m);
            Agregar(2, mes, 6, "Pago a suplidor", "TRF", debito, 42_300.50m);
            Agregar(2, mes, 12, "Pago de nómina empleados", "NOM", debito, 96_000m);
            Agregar(2, mes, 16, "Cobro factura cliente", "DEP", credito, 73_450m + mes * 900m);
            Agregar(2, mes, 22, "Pago DGII (ITBIS)", "IMP", debito, 18_760.40m + mes * 210m);
            Agregar(2, mes, 28, "Depósito en efectivo", "DEP", credito, 25_000m);

            // Cuenta 3: ahorros en dólares, pocos movimientos.
            Agregar(3, mes, 3, "Transferencia recibida", "TRF", credito, 250m);
            if (mes % 3 == 0)
                Agregar(3, mes, 18, "Retiro en ventanilla", "RET", debito, 400m);
        }

        return lista;
    }
}
