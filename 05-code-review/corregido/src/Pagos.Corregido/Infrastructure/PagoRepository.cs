using Dapper;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Pagos.Corregido.Application;
using Pagos.Corregido.Domain;

namespace Pagos.Corregido.Infrastructure;

// PARA USAR ESTE ARCHIVO
// Qué hace: acceso a datos con Dapper: SQL con parámetros (@Monto, nunca concatenado), transacción y JOIN paginado.
// Dónde va: Infrastructure/
// Depende de: IPagoRepository, Pago, ConnectionStrings:Pagos y las tablas de CrearTablas.sql.
// Registrar: builder.Services.AddScoped<IPagoRepository, PagoRepository>(); (ya está dentro de AddPagos)
public sealed class PagoRepository : IPagoRepository
{
    private readonly string _cadenaConexion;

    public PagoRepository(IConfiguration configuracion)
    {
        // CAMBIA AQUÍ: nombre de la cadena. En desarrollo va en user-secrets; en producción, variable de entorno o Key Vault.
        _cadenaConexion = configuracion.GetConnectionString("Pagos")
            ?? throw new InvalidOperationException("Falta ConnectionStrings:Pagos en la configuración.");
    }

    public async Task<Pago?> BuscarPorClaveAsync(string claveIdempotencia, CancellationToken ct)
    {
        const string sql = """
            SELECT Id, ClaveIdempotencia, ClienteId, PrestamoId, Ultimos4Tarjeta, TipoTarjeta,
                   Monto, Comision, CodigoAutorizacion, FechaUtc
            FROM Pagos
            WHERE ClaveIdempotencia = @claveIdempotencia
            """;

        await using var conexion = new SqlConnection(_cadenaConexion);
        return await conexion.QuerySingleOrDefaultAsync<Pago>(
            new CommandDefinition(sql, new { claveIdempotencia }, cancellationToken: ct));
    }

    public async Task<PrestamoCliente?> BuscarPrestamoAsync(int prestamoId, int clienteId, CancellationToken ct)
    {
        const string sql = """
            SELECT p.Id AS PrestamoId, p.ClienteId, p.SaldoPendiente, c.Email AS EmailCliente
            FROM Prestamos p
            JOIN Clientes c ON c.Id = p.ClienteId
            WHERE p.Id = @prestamoId AND p.ClienteId = @clienteId
            """;

        await using var conexion = new SqlConnection(_cadenaConexion);
        return await conexion.QuerySingleOrDefaultAsync<PrestamoCliente>(
            new CommandDefinition(sql, new { prestamoId, clienteId }, cancellationToken: ct));
    }

    public async Task RegistrarAprobadoAsync(Pago pago, CancellationToken ct)
    {
        const string insertarPago = """
            INSERT INTO Pagos (Id, ClaveIdempotencia, ClienteId, PrestamoId, Ultimos4Tarjeta, TipoTarjeta,
                               Monto, Comision, CodigoAutorizacion, FechaUtc)
            VALUES (@Id, @ClaveIdempotencia, @ClienteId, @PrestamoId, @Ultimos4Tarjeta, @TipoTarjeta,
                    @Monto, @Comision, @CodigoAutorizacion, @FechaUtc)
            """;
        const string rebajarSaldo = "UPDATE Prestamos SET SaldoPendiente = SaldoPendiente - @Monto WHERE Id = @PrestamoId";

        await using var conexion = new SqlConnection(_cadenaConexion);
        await conexion.OpenAsync(ct);

        // PASO 1: abrir la transacción. Si algo falla antes del Commit, el await using hace rollback solo.
        await using var transaccion = await conexion.BeginTransactionAsync(ct);
        try
        {
            // PASO 2: insertar el pago y rebajar el saldo dentro de la MISMA transacción.
            await conexion.ExecuteAsync(new CommandDefinition(insertarPago, pago, transaccion, cancellationToken: ct));
            var filas = await conexion.ExecuteAsync(
                new CommandDefinition(rebajarSaldo, new { pago.Monto, pago.PrestamoId }, transaccion, cancellationToken: ct));

            // OJO: un UPDATE que no encuentra la fila no da error; hay que mirar cuántas filas tocó.
            if (filas != 1)
                throw new InvalidOperationException($"No se encontró el préstamo {pago.PrestamoId}.");

            // PASO 3: confirmar.
            await transaccion.CommitAsync(ct);
        }
        catch (SqlException ex) when (ex.Number is 2601 or 2627)
        {
            // 2601/2627 = choque con el índice único UX_Pagos_ClaveIdempotencia: otra petición con la misma clave llegó primero.
            throw new PagoDuplicadoException(pago.ClaveIdempotencia);
        }
    }

    public async Task<IReadOnlyList<PagoHistorialDto>> ObtenerHistorialAsync(int clienteId, int pagina, int tamanoPagina, CancellationToken ct)
    {
        // Un solo SELECT con JOIN y paginado (en el PR era 1 consulta + 1 más por cada pago: N+1).
        const string sql = """
            SELECT p.Id, p.PrestamoId, pr.Descripcion AS DescripcionPrestamo, p.Monto, p.Comision,
                   p.Ultimos4Tarjeta, p.FechaUtc
            FROM Pagos p
            JOIN Prestamos pr ON pr.Id = p.PrestamoId
            WHERE p.ClienteId = @clienteId
            ORDER BY p.FechaUtc DESC
            OFFSET @saltar ROWS FETCH NEXT @tomar ROWS ONLY
            """;

        await using var conexion = new SqlConnection(_cadenaConexion);
        var filas = await conexion.QueryAsync<PagoHistorialDto>(new CommandDefinition(sql,
            new { clienteId, saltar = (pagina - 1) * tamanoPagina, tomar = tamanoPagina }, cancellationToken: ct));
        return filas.AsList();
    }
}
