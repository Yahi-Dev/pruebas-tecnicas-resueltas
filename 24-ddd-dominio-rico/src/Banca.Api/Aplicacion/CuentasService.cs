// PARA USAR ESTE ARCHIVO
// Qué hace: los casos de uso. Con un dominio rico quedan cortos y todos iguales: cargar, llamar a UN método de la
//           cuenta y guardar. Aquí no hay ni un if del negocio; si hiciera falta uno, iría en Cuenta.
// Dónde va: Banca.Api/Aplicacion/ (en una solución por capas, en Application: ver el proyecto 23).
// Registrar: builder.Services.AddScoped<CuentasService>(); en Program.cs
// OJO: dos retiros al mismo tiempo sobre la misma cuenta podrían pasar los dos la regla del saldo. Para eso está el
//      control de concurrencia (RowVersion) del proyecto 08.

using System.Globalization;
using Banca.Api.Datos;
using Banca.Domain.Comun;
using Banca.Domain.Cuentas;
using Microsoft.EntityFrameworkCore;

namespace Banca.Api.Aplicacion;

public class CuentasService(BancaDbContext db, TimeProvider reloj)
{
    public const int MovimientosEnDetalle = 10;

    public async Task<CuentaDetalleDto> ObtenerAsync(string numero, CancellationToken ct)
    {
        var cuenta = await db.Cuentas
            .AsNoTracking()
            .Include(c => c.Movimientos.OrderByDescending(m => m.Id).Take(MovimientosEnDetalle))
            .FirstOrDefaultAsync(c => c.Numero == numero, ct) ?? throw NoExiste(numero);
        return CuentaDetalleDto.Desde(cuenta);
    }

    public async Task<CuentaDto> AbrirAsync(AbrirCuentaRequest datos, CancellationToken ct)
    {
        var cuenta = Cuenta.Abrir(await SiguienteNumeroAsync(ct), datos.Titular, datos.Moneda, Ahora());
        db.Cuentas.Add(cuenta);
        await db.SaveChangesAsync(ct);
        return CuentaDto.Desde(cuenta);
    }

    public async Task<CuentaDto> DepositarAsync(string numero, OperacionRequest datos, CancellationToken ct)
    {
        var cuenta = await BuscarAsync(numero, ct);
        cuenta.Depositar(Dinero.De(datos.Monto, datos.Moneda), Ahora(), datos.Concepto);
        await db.SaveChangesAsync(ct);
        return CuentaDto.Desde(cuenta);
    }

    public async Task<CuentaDto> RetirarAsync(string numero, OperacionRequest datos, CancellationToken ct)
    {
        var cuenta = await BuscarAsync(numero, ct);
        cuenta.Retirar(Dinero.De(datos.Monto, datos.Moneda), Ahora(), datos.Concepto);
        await db.SaveChangesAsync(ct);
        return CuentaDto.Desde(cuenta);
    }

    public async Task<TransferenciaDto> TransferirAsync(TransferenciaRequest datos, CancellationToken ct)
    {
        var origen = await BuscarAsync(datos.Origen, ct);
        var destino = await BuscarAsync(datos.Destino, ct);

        origen.Transferir(destino, Dinero.De(datos.Monto, datos.Moneda), Ahora());

        // Un solo SaveChanges: las dos cuentas y sus movimientos se guardan juntos o no se guarda nada.
        await db.SaveChangesAsync(ct);
        return new TransferenciaDto(CuentaDto.Desde(origen), CuentaDto.Desde(destino));
    }

    public async Task<CuentaDto> BloquearAsync(string numero, BloqueoRequest datos, CancellationToken ct)
    {
        var cuenta = await BuscarAsync(numero, ct);
        cuenta.Bloquear(datos.Motivo, Ahora());
        await db.SaveChangesAsync(ct);
        return CuentaDto.Desde(cuenta);
    }

    // Para cambiarla: con seguimiento y sin movimientos (los nuevos se agregan igual y se guardan).
    private async Task<Cuenta> BuscarAsync(string numero, CancellationToken ct) =>
        await db.Cuentas.FirstOrDefaultAsync(c => c.Numero == numero, ct) ?? throw NoExiste(numero);

    // OJO: el último número + 1 alcanza para la prueba; en producción, una SEQUENCE de la base.
    private async Task<string> SiguienteNumeroAsync(CancellationToken ct)
    {
        var ultimo = await db.Cuentas.MaxAsync(c => (string?)c.Numero, ct);
        return ultimo is null
            ? "1000000001"
            : (long.Parse(ultimo, CultureInfo.InvariantCulture) + 1).ToString(CultureInfo.InvariantCulture);
    }

    private DateTime Ahora() => reloj.GetUtcNow().UtcDateTime;

    private static NoEncontradoException NoExiste(string numero) => new($"No existe la cuenta {numero}.");
}

public class NoEncontradoException(string mensaje) : Exception(mensaje);
