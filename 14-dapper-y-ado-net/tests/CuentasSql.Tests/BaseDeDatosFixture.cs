// PARA USAR ESTE ARCHIVO
// Qué hace: crea una base de datos temporal en SQL Server con sql/02-esquema.sql y sql/03-datos.sql antes de los tests
//           y la borra al final. Todas las clases con [Collection("BaseDeDatos")] la comparten y corren una detrás de otra.
// Dónde va: tests/CuentasSql.Tests/
// Depende de: un SQL Server. Por defecto LocalDB (viene con Visual Studio en Windows).
// CAMBIA AQUÍ: con otro servidor (por ejemplo SQL Server en Docker), pon la cadena hacia master en la variable de
//              entorno CUENTAS_SQL_SERVIDOR: "Server=localhost,1433;User Id=sa;Password=...;TrustServerCertificate=True".

using System.Text.RegularExpressions;
using CuentasSql.Api.Datos;
using Microsoft.Data.SqlClient;

namespace CuentasSql.Tests;

public sealed class BaseDeDatosFixture : IAsyncLifetime
{
    private static readonly string Servidor = Environment.GetEnvironmentVariable("CUENTAS_SQL_SERVIDOR")
        ?? @"Server=(localdb)\MSSQLLocalDB;Trusted_Connection=True;TrustServerCertificate=True";

    private readonly string _nombre = $"CuentasDapperAdo_Pruebas_{Guid.NewGuid():N}";

    public string CadenaConexion { get; private set; } = "";

    public FabricaConexiones Conexiones => new(CadenaConexion);

    public async Task InitializeAsync()
    {
        await EjecutarAsync(Servidor, $"CREATE DATABASE [{_nombre}];");
        CadenaConexion = new SqlConnectionStringBuilder(Servidor) { InitialCatalog = _nombre }.ConnectionString;

        foreach (var archivo in new[] { "02-esquema.sql", "03-datos.sql" })
        {
            var script = await File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, "sql", archivo));
            // GO no es T-SQL: lo entienden sqlcmd y SSMS. Desde código hay que partir el script y mandar cada lote.
            foreach (var lote in Regex.Split(script, @"^\s*GO\s*$", RegexOptions.Multiline | RegexOptions.IgnoreCase))
                if (!string.IsNullOrWhiteSpace(lote))
                    await EjecutarAsync(CadenaConexion, lote);
        }
    }

    public async Task DisposeAsync()
    {
        // SIN ESTO NO FUNCIONA: el pool deja conexiones abiertas a la base y el DROP falla con
        // "Cannot drop database ... because it is currently in use."
        SqlConnection.ClearAllPools();
        await EjecutarAsync(Servidor, $"ALTER DATABASE [{_nombre}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [{_nombre}];");
    }

    private static async Task EjecutarAsync(string cadena, string sql)
    {
        await using var conexion = new SqlConnection(cadena);
        await using var comando = new SqlCommand(sql, conexion);
        await conexion.OpenAsync();
        await comando.ExecuteNonQueryAsync();
    }
}

[CollectionDefinition("BaseDeDatos")]
public class ColeccionBaseDeDatos : ICollectionFixture<BaseDeDatosFixture>
{
}
