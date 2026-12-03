// PARA USAR ESTE ARCHIVO
// Qué hace: el mismo CRUD y la misma transferencia que CuentasRepositorioAdo, con Dapper: el SQL lo escribes tú,
//           pero Dapper crea los parámetros a partir de un objeto y llena las clases con el resultado.
// Dónde va: Datos/
// Depende de: Dapper 2.1.66, Microsoft.Data.SqlClient 5.2.3, Modelos.cs y ErroresSql.cs.
// VA CONECTADO CON: sql/02-esquema.sql y Program.cs (es el que se usa por defecto, "AccesoDatos": "Dapper").

using System.Data;
using Dapper;
using Microsoft.Data.SqlClient;

namespace CuentasSql.Api.Datos;

public class CuentasRepositorioDapper(FabricaConexiones conexiones) : ICuentasRepositorio
{
    private const string Columnas = "Id, NumeroCuenta, Titular, Tipo, Saldo, Activa, FechaCreacion";

    public async Task<IReadOnlyList<Cuenta>> BuscarAsync(string? titular, bool soloActivas, CancellationToken ct = default)
    {
        const string sql = $"""
            SELECT {Columnas}
            FROM   dbo.Cuentas
            WHERE  (@Titular IS NULL OR Titular LIKE '%' + @Titular + '%')
              AND  (@SoloActivas = 0 OR Activa = 1)
            ORDER BY Id;
            """;

        // Dapper abre la conexión si está cerrada y la deja como estaba al terminar: no hace falta OpenAsync.
        await using var conexion = conexiones.Crear();

        // PASO 1: los parámetros salen de un objeto anónimo, por nombre (@Titular <- Titular). Un null se manda como NULL.
        // CommandDefinition es la forma de pasarle el CancellationToken.
        var cuentas = await conexion.QueryAsync<Cuenta>(
            new CommandDefinition(sql, new { Titular = titular, SoloActivas = soloActivas }, cancellationToken: ct));
        return cuentas.AsList();
    }

    public async Task<Cuenta?> ObtenerAsync(int id, CancellationToken ct = default)
    {
        await using var conexion = conexiones.Crear();
        // QuerySingleOrDefault: null si no hay filas y excepción si hay más de una (QueryFirstOrDefault no revisa eso).
        return await conexion.QuerySingleOrDefaultAsync<Cuenta>(
            new CommandDefinition($"SELECT {Columnas} FROM dbo.Cuentas WHERE Id = @Id;", new { Id = id }, cancellationToken: ct));
    }

    public async Task<int> CrearAsync(CrearCuentaRequest datos, CancellationToken ct = default)
    {
        // PASO 2: con parámetros de salida hace falta DynamicParameters en vez de un objeto anónimo.
        var parametros = new DynamicParameters();
        parametros.Add("NumeroCuenta", datos.NumeroCuenta);
        parametros.Add("Titular", datos.Titular);
        // OJO: un enum Dapper lo manda como número (0, 1). La columna espera el texto ('Ahorro'): ToString().
        parametros.Add("Tipo", datos.Tipo.ToString());
        parametros.Add("SaldoInicial", datos.SaldoInicial);
        parametros.Add("Id", dbType: DbType.Int32, direction: ParameterDirection.Output);

        await using var conexion = conexiones.Crear();
        try
        {
            // SIN ESTO NO FUNCIONA: commandType: CommandType.StoredProcedure (mismo error que en ADO.NET:
            // "Procedure or function 'sp_Cuentas_Crear' expects parameter '@NumeroCuenta', which was not supplied.").
            await conexion.ExecuteAsync(new CommandDefinition(
                "dbo.sp_Cuentas_Crear", parametros, commandType: CommandType.StoredProcedure, cancellationToken: ct));
        }
        catch (SqlException ex) when (ErroresSql.EsDuplicado(ex))
        {
            throw new ConflictoException($"Ya existe una cuenta con el número {datos.NumeroCuenta}.");
        }

        return parametros.Get<int>("Id");   // el valor de salida, después de ejecutar
    }

    public async Task<bool> ActualizarAsync(int id, ActualizarCuentaRequest datos, CancellationToken ct = default)
    {
        const string sql = "UPDATE dbo.Cuentas SET Titular = @Titular, Tipo = @Tipo, Activa = @Activa WHERE Id = @Id;";

        await using var conexion = conexiones.Crear();
        // ExecuteAsync devuelve las filas afectadas, igual que ExecuteNonQuery.
        var filas = await conexion.ExecuteAsync(new CommandDefinition(
            sql, new { datos.Titular, Tipo = datos.Tipo.ToString(), datos.Activa, Id = id }, cancellationToken: ct));
        return filas == 1;
    }

    public async Task<bool> EliminarAsync(int id, CancellationToken ct = default)
    {
        await using var conexion = conexiones.Crear();
        try
        {
            return await conexion.ExecuteAsync(new CommandDefinition(
                "DELETE FROM dbo.Cuentas WHERE Id = @Id;", new { Id = id }, cancellationToken: ct)) == 1;
        }
        catch (SqlException ex) when (ex.Number == ErroresSql.ConflictoDeRestriccion)
        {
            throw new ConflictoException("La cuenta tiene movimientos: desactívala en vez de borrarla.");
        }
    }

    public async Task TransferirAsync(int origenId, int destinoId, decimal monto, CancellationToken ct = default)
    {
        CuentasRepositorioAdo.ValidarTransferencia(origenId, destinoId, monto);

        await using var conexion = conexiones.Crear();
        // SIN ESTO NO FUNCIONA: para una transacción la conexión tiene que estar abierta
        // ("Invalid operation. The connection is closed.").
        await conexion.OpenAsync(ct);
        await using var transaccion = await conexion.BeginTransactionAsync(ct);
        try
        {
            const string leerSaldo = "SELECT Saldo FROM dbo.Cuentas WITH (UPDLOCK, ROWLOCK) WHERE Id = @Id AND Activa = 1;";

            // PASO 3: cada llamada lleva la transacción (argumento transaction). Si falta, el mismo error que en ADO.NET:
            // "... requires the command to have a transaction when the connection assigned to the command is in a
            // pending local transaction."
            var saldoOrigen = await conexion.QuerySingleOrDefaultAsync<decimal?>(
                                  new CommandDefinition(leerSaldo, new { Id = origenId }, transaccion, cancellationToken: ct))
                              ?? throw new CuentaNoEncontradaException(origenId);
            _ = await conexion.QuerySingleOrDefaultAsync<decimal?>(
                    new CommandDefinition(leerSaldo, new { Id = destinoId }, transaccion, cancellationToken: ct))
                ?? throw new CuentaNoEncontradaException(destinoId);

            if (saldoOrigen < monto)
                throw new OperacionRechazadaException("Saldo insuficiente.");

            const string mover = """
                UPDATE dbo.Cuentas SET Saldo = Saldo + @Variacion WHERE Id = @CuentaId;
                INSERT INTO dbo.Movimientos (CuentaId, Tipo, Monto, Referencia) VALUES (@CuentaId, @Tipo, @Monto, @Referencia);
                """;

            // Con una lista de objetos, Dapper ejecuta el comando una vez por cada elemento.
            var referencia = Guid.NewGuid();
            await conexion.ExecuteAsync(new CommandDefinition(mover, new[]
            {
                new { CuentaId = origenId, Variacion = -monto, Tipo = "Debito", Monto = monto, Referencia = referencia },
                new { CuentaId = destinoId, Variacion = monto, Tipo = "Credito", Monto = monto, Referencia = referencia }
            }, transaccion, cancellationToken: ct));

            await transaccion.CommitAsync(ct);
        }
        catch
        {
            // Connection es null si SQL Server ya la deshizo (deadlock): no hay nada que deshacer.
            if (transaccion.Connection is not null)
                await transaccion.RollbackAsync(CancellationToken.None);
            throw;
        }
    }

    public async Task TransferirConProcedimientoAsync(int origenId, int destinoId, decimal monto, CancellationToken ct = default)
    {
        await using var conexion = conexiones.Crear();
        try
        {
            await conexion.ExecuteAsync(new CommandDefinition(
                "dbo.sp_Transferir",
                new { OrigenId = origenId, DestinoId = destinoId, Monto = monto },
                commandType: CommandType.StoredProcedure,
                cancellationToken: ct));
        }
        catch (SqlException ex) when (ErroresSql.EsDeNegocio(ex))
        {
            throw ErroresSql.Traducir(ex);
        }
    }
}
