// PARA USAR ESTE ARCHIVO
// Qué hace: el contrato del acceso a datos. Lo cumplen CuentasRepositorioAdo y CuentasRepositorioDapper, así el
//           controller no sabe cuál se usa (se elige en Program.cs con "AccesoDatos").
// Dónde va: Datos/
// Errores: CuentaNoEncontradaException (404), ConflictoException (409) y OperacionRechazadaException (422).

namespace CuentasSql.Api.Datos;

public interface ICuentasRepositorio
{
    Task<IReadOnlyList<Cuenta>> BuscarAsync(string? titular, bool soloActivas, CancellationToken ct = default);

    Task<Cuenta?> ObtenerAsync(int id, CancellationToken ct = default);

    // Con el procedimiento sp_Cuentas_Crear; devuelve el Id nuevo.
    Task<int> CrearAsync(CrearCuentaRequest datos, CancellationToken ct = default);

    // false si la cuenta no existe.
    Task<bool> ActualizarAsync(int id, ActualizarCuentaRequest datos, CancellationToken ct = default);

    // false si no existe; ConflictoException si tiene movimientos.
    Task<bool> EliminarAsync(int id, CancellationToken ct = default);

    // Transacción manejada desde C# (BeginTransaction / Commit / Rollback).
    Task TransferirAsync(int origenId, int destinoId, decimal monto, CancellationToken ct = default);

    // La misma operación hecha por el procedimiento sp_Transferir.
    Task TransferirConProcedimientoAsync(int origenId, int destinoId, decimal monto, CancellationToken ct = default);
}
