// PARA USAR ESTE ARCHIVO
// Qué hace: las excepciones de la aplicación, la fábrica de conexiones y la traducción de los errores de SQL Server
//           (SqlException.Number) a esas excepciones, para responder 404, 409 o 422 en vez de 500.
// Dónde va: Datos/
// Depende de: Microsoft.Data.SqlClient.
// VA CONECTADO CON: sql/02-esquema.sql (los THROW 5000x de sp_Transferir) y Errores/ManejadorErrores.cs.

using Microsoft.Data.SqlClient;

namespace CuentasSql.Api.Datos;

public class CuentaNoEncontradaException(string mensaje) : Exception(mensaje)
{
    public CuentaNoEncontradaException(int id) : this($"La cuenta {id} no existe o está inactiva.") { }
}

public class ConflictoException(string mensaje) : Exception(mensaje);

public class OperacionRechazadaException(string mensaje) : Exception(mensaje);

// Una conexión nueva por operación: el pool de ADO.NET reutiliza las conexiones físicas, abrir y cerrar es barato.
// OJO: no la registres como una SqlConnection compartida (singleton): SqlConnection no es thread-safe.
public sealed class FabricaConexiones(string cadenaConexion)
{
    public SqlConnection Crear() => new(cadenaConexion);
}

public static class ErroresSql
{
    public const int LlaveDuplicada = 2627;          // PRIMARY KEY o UNIQUE constraint
    public const int IndiceUnicoDuplicado = 2601;    // CREATE UNIQUE INDEX
    public const int ConflictoDeRestriccion = 547;   // FOREIGN KEY o CHECK

    // Los THROW de sp_Transferir.
    public const int SaldoInsuficiente = 50001;
    public const int CuentaInexistente = 50002;
    public const int MontoInvalido = 50003;
    public const int MismaCuenta = 50004;

    public static bool EsDuplicado(SqlException ex) => ex.Number is LlaveDuplicada or IndiceUnicoDuplicado;

    public static bool EsDeNegocio(SqlException ex) => ex.Number is >= SaldoInsuficiente and <= MismaCuenta;

    // El mensaje del THROW llega en ex.Message, tal cual se escribió en el procedimiento.
    public static Exception Traducir(SqlException ex) => ex.Number switch
    {
        CuentaInexistente => new CuentaNoEncontradaException(ex.Message),
        _ => new OperacionRechazadaException(ex.Message)
    };
}
