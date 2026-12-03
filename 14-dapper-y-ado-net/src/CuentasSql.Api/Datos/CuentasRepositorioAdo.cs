// PARA USAR ESTE ARCHIVO
// Qué hace: el CRUD de cuentas y la transferencia con ADO.NET puro: SqlConnection, SqlCommand con parámetros,
//           SqlDataReader, procedimientos almacenados y SqlTransaction. Es lo que Dapper y EF Core hacen por debajo.
// Dónde va: Datos/
// Depende de: Microsoft.Data.SqlClient 5.2.3, Modelos.cs y ErroresSql.cs (FabricaConexiones y excepciones).
// VA CONECTADO CON: sql/02-esquema.sql y Program.cs (se usa con "AccesoDatos": "Ado").

using System.Data;
using Microsoft.Data.SqlClient;

namespace CuentasSql.Api.Datos;

public class CuentasRepositorioAdo(FabricaConexiones conexiones) : ICuentasRepositorio
{
    private const string Columnas = "Id, NumeroCuenta, Titular, Tipo, Saldo, Activa, FechaCreacion";

    public async Task<IReadOnlyList<Cuenta>> BuscarAsync(string? titular, bool soloActivas, CancellationToken ct = default)
    {
        // OJO: el filtro opcional va con parámetros (@Titular IS NULL OR ...), nunca concatenando el texto que manda el
        //      usuario: "WHERE Titular LIKE '%" + titular + "%'" es inyección SQL.
        const string sql = $"""
            SELECT {Columnas}
            FROM   dbo.Cuentas
            WHERE  (@Titular IS NULL OR Titular LIKE '%' + @Titular + '%')
              AND  (@SoloActivas = 0 OR Activa = 1)
            ORDER BY Id;
            """;

        // PASO 1: conexión y comando con "await using": se cierran y vuelven al pool aunque haya una excepción.
        await using var conexion = conexiones.Crear();
        await using var comando = new SqlCommand(sql, conexion);

        // PASO 2: parámetros con tipo y tamaño.
        // SIN ESTO NO FUNCIONA: el DBNull.Value. Con un null de C#, el parámetro no se manda y SQL Server responde
        // "The parameterized query '(@Titular nvarchar(100),...' expects the parameter '@Titular', which was not supplied."
        comando.Parameters.Add("@Titular", SqlDbType.NVarChar, 100).Value = (object?)titular ?? DBNull.Value;
        comando.Parameters.Add("@SoloActivas", SqlDbType.Bit).Value = soloActivas;

        // PASO 3: abrir lo más tarde posible y leer fila por fila.
        await conexion.OpenAsync(ct);
        await using var lector = await comando.ExecuteReaderAsync(ct);

        var cuentas = new List<Cuenta>();
        while (await lector.ReadAsync(ct))
            cuentas.Add(Leer(lector));
        return cuentas;
    }

    public async Task<Cuenta?> ObtenerAsync(int id, CancellationToken ct = default)
    {
        const string sql = $"SELECT {Columnas} FROM dbo.Cuentas WHERE Id = @Id;";

        await using var conexion = conexiones.Crear();
        await using var comando = new SqlCommand(sql, conexion);
        comando.Parameters.Add("@Id", SqlDbType.Int).Value = id;

        await conexion.OpenAsync(ct);
        await using var lector = await comando.ExecuteReaderAsync(CommandBehavior.SingleRow, ct);
        return await lector.ReadAsync(ct) ? Leer(lector) : null;
    }

    public async Task<int> CrearAsync(CrearCuentaRequest datos, CancellationToken ct = default)
    {
        await using var conexion = conexiones.Crear();
        // SIN ESTO NO FUNCIONA: CommandType.StoredProcedure. Sin él, el texto se ejecuta como una consulta que llama al
        // procedimiento sin argumentos: "Procedure or function 'sp_Cuentas_Crear' expects parameter '@NumeroCuenta',
        // which was not supplied."
        await using var comando = new SqlCommand("dbo.sp_Cuentas_Crear", conexion) { CommandType = CommandType.StoredProcedure };
        comando.Parameters.Add("@NumeroCuenta", SqlDbType.VarChar, 20).Value = datos.NumeroCuenta;
        comando.Parameters.Add("@Titular", SqlDbType.NVarChar, 100).Value = datos.Titular;
        comando.Parameters.Add("@Tipo", SqlDbType.VarChar, 10).Value = datos.Tipo.ToString();
        comando.Parameters.Add(new SqlParameter("@SaldoInicial", SqlDbType.Decimal) { Precision = 18, Scale = 2, Value = datos.SaldoInicial });

        // Parámetro de salida: se declara con Direction = Output y se lee DESPUÉS de ejecutar.
        var id = comando.Parameters.Add("@Id", SqlDbType.Int);
        id.Direction = ParameterDirection.Output;

        await conexion.OpenAsync(ct);
        try
        {
            await comando.ExecuteNonQueryAsync(ct);
        }
        catch (SqlException ex) when (ErroresSql.EsDuplicado(ex))
        {
            throw new ConflictoException($"Ya existe una cuenta con el número {datos.NumeroCuenta}.");
        }

        return (int)id.Value;
    }

    public async Task<bool> ActualizarAsync(int id, ActualizarCuentaRequest datos, CancellationToken ct = default)
    {
        const string sql = "UPDATE dbo.Cuentas SET Titular = @Titular, Tipo = @Tipo, Activa = @Activa WHERE Id = @Id;";

        await using var conexion = conexiones.Crear();
        await using var comando = new SqlCommand(sql, conexion);
        comando.Parameters.Add("@Titular", SqlDbType.NVarChar, 100).Value = datos.Titular;
        comando.Parameters.Add("@Tipo", SqlDbType.VarChar, 10).Value = datos.Tipo.ToString();
        comando.Parameters.Add("@Activa", SqlDbType.Bit).Value = datos.Activa;
        comando.Parameters.Add("@Id", SqlDbType.Int).Value = id;

        await conexion.OpenAsync(ct);
        // ExecuteNonQuery devuelve las filas afectadas: 0 significa que el Id no existe.
        return await comando.ExecuteNonQueryAsync(ct) == 1;
    }

    public async Task<bool> EliminarAsync(int id, CancellationToken ct = default)
    {
        await using var conexion = conexiones.Crear();
        await using var comando = new SqlCommand("DELETE FROM dbo.Cuentas WHERE Id = @Id;", conexion);
        comando.Parameters.Add("@Id", SqlDbType.Int).Value = id;

        await conexion.OpenAsync(ct);
        try
        {
            return await comando.ExecuteNonQueryAsync(ct) == 1;
        }
        catch (SqlException ex) when (ex.Number == ErroresSql.ConflictoDeRestriccion)
        {
            throw new ConflictoException("La cuenta tiene movimientos: desactívala en vez de borrarla.");
        }
    }

    public async Task TransferirAsync(int origenId, int destinoId, decimal monto, CancellationToken ct = default)
    {
        ValidarTransferencia(origenId, destinoId, monto);

        await using var conexion = conexiones.Crear();
        await conexion.OpenAsync(ct);

        // PASO 1: la transacción sale de la conexión abierta.
        await using var transaccion = (SqlTransaction)await conexion.BeginTransactionAsync(ct);
        try
        {
            // PASO 2: leer y bloquear las dos filas. Si otra transferencia de la misma cuenta llega a la vez, espera aquí.
            var saldoOrigen = await LeerSaldoBloqueandoAsync(conexion, transaccion, origenId, ct)
                              ?? throw new CuentaNoEncontradaException(origenId);
            _ = await LeerSaldoBloqueandoAsync(conexion, transaccion, destinoId, ct)
                ?? throw new CuentaNoEncontradaException(destinoId);

            if (saldoOrigen < monto)
                throw new OperacionRechazadaException("Saldo insuficiente.");

            // PASO 3: los dos movimientos con la misma referencia.
            var referencia = Guid.NewGuid();
            await MoverAsync(conexion, transaccion, origenId, -monto, "Debito", referencia, ct);
            await MoverAsync(conexion, transaccion, destinoId, monto, "Credito", referencia, ct);

            // PASO 4: confirmar. Hasta aquí nada es visible para otras conexiones.
            await transaccion.CommitAsync(ct);
        }
        catch
        {
            // Deshacer todo. Si SQL Server ya la deshizo (por ejemplo, fue víctima de un deadlock), Connection es null y
            // llamar a Rollback lanzaría "This SqlTransaction has completed; it is no longer usable."
            if (transaccion.Connection is not null)
                await transaccion.RollbackAsync(CancellationToken.None);
            throw;
        }
    }

    public async Task TransferirConProcedimientoAsync(int origenId, int destinoId, decimal monto, CancellationToken ct = default)
    {
        await using var conexion = conexiones.Crear();
        await using var comando = new SqlCommand("dbo.sp_Transferir", conexion) { CommandType = CommandType.StoredProcedure };
        comando.Parameters.Add("@OrigenId", SqlDbType.Int).Value = origenId;
        comando.Parameters.Add("@DestinoId", SqlDbType.Int).Value = destinoId;
        comando.Parameters.Add(new SqlParameter("@Monto", SqlDbType.Decimal) { Precision = 18, Scale = 2, Value = monto });

        await conexion.OpenAsync(ct);
        try
        {
            await comando.ExecuteNonQueryAsync(ct);
        }
        catch (SqlException ex) when (ErroresSql.EsDeNegocio(ex))
        {
            throw ErroresSql.Traducir(ex);
        }
    }

    // Saldo de una cuenta activa, con la fila bloqueada hasta el final de la transacción; null si no existe.
    private static async Task<decimal?> LeerSaldoBloqueandoAsync(
        SqlConnection conexion, SqlTransaction transaccion, int cuentaId, CancellationToken ct)
    {
        // SIN ESTO NO FUNCIONA: pasar la transacción al comando (tercer argumento). Si falta: "BeginExecuteReader requires the
        // command to have a transaction when the connection assigned to the command is in a pending local transaction."
        await using var comando = new SqlCommand(
            "SELECT Saldo FROM dbo.Cuentas WITH (UPDLOCK, ROWLOCK) WHERE Id = @Id AND Activa = 1;", conexion, transaccion);
        comando.Parameters.Add("@Id", SqlDbType.Int).Value = cuentaId;

        // ExecuteScalar devuelve la primera columna de la primera fila, o null si no hay filas.
        return await comando.ExecuteScalarAsync(ct) as decimal?;
    }

    private static async Task MoverAsync(SqlConnection conexion, SqlTransaction transaccion, int cuentaId,
        decimal variacion, string tipo, Guid referencia, CancellationToken ct)
    {
        const string sql = """
            UPDATE dbo.Cuentas SET Saldo = Saldo + @Variacion WHERE Id = @CuentaId;
            INSERT INTO dbo.Movimientos (CuentaId, Tipo, Monto, Referencia) VALUES (@CuentaId, @Tipo, @Monto, @Referencia);
            """;

        await using var comando = new SqlCommand(sql, conexion, transaccion);
        comando.Parameters.Add(new SqlParameter("@Variacion", SqlDbType.Decimal) { Precision = 18, Scale = 2, Value = variacion });
        comando.Parameters.Add(new SqlParameter("@Monto", SqlDbType.Decimal) { Precision = 18, Scale = 2, Value = Math.Abs(variacion) });
        comando.Parameters.Add("@CuentaId", SqlDbType.Int).Value = cuentaId;
        comando.Parameters.Add("@Tipo", SqlDbType.VarChar, 10).Value = tipo;
        comando.Parameters.Add("@Referencia", SqlDbType.UniqueIdentifier).Value = referencia;
        await comando.ExecuteNonQueryAsync(ct);
    }

    // Del lector a la clase, columna por columna. GetOrdinal busca la posición por nombre (más claro que lector[3]).
    private static Cuenta Leer(SqlDataReader lector) => new()
    {
        Id = lector.GetInt32(lector.GetOrdinal("Id")),
        NumeroCuenta = lector.GetString(lector.GetOrdinal("NumeroCuenta")),
        Titular = lector.GetString(lector.GetOrdinal("Titular")),
        Tipo = Enum.Parse<TipoCuenta>(lector.GetString(lector.GetOrdinal("Tipo"))),
        Saldo = lector.GetDecimal(lector.GetOrdinal("Saldo")),
        Activa = lector.GetBoolean(lector.GetOrdinal("Activa")),
        FechaCreacion = lector.GetDateTime(lector.GetOrdinal("FechaCreacion"))
    };
    // OJO: una columna que admite NULL se lee con lector.IsDBNull(i) ? null : lector.GetString(i); GetString sobre un
    //      NULL lanza "Data is Null. This method or property cannot be called on Null values."

    internal static void ValidarTransferencia(int origenId, int destinoId, decimal monto)
    {
        if (monto <= 0)
            throw new OperacionRechazadaException("El monto debe ser mayor que cero.");
        if (origenId == destinoId)
            throw new OperacionRechazadaException("La cuenta de origen y la de destino son la misma.");
    }
}
