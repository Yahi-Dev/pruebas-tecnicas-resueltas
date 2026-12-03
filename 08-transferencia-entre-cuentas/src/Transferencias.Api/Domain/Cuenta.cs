// PARA USAR ESTE ARCHIVO
// Qué hace: entidad Cuenta con su saldo y el RowVersion que se usa para la concurrencia optimista.
// Dónde va: Domain/
// Depende de: nada (solo el atributo [Timestamp] de System.ComponentModel.DataAnnotations).
// VA CONECTADO CON: Infrastructure/AppDbContext.cs (DbSet<Cuenta>, HasPrecision del saldo y ajuste del RowVersion para SQLite).

using System.ComponentModel.DataAnnotations;

namespace Transferencias.Api.Domain;

public class Cuenta
{
    public int Id { get; set; }

    // CAMBIA AQUÍ: formato del número de cuenta que pida tu enunciado.
    public string Numero { get; set; } = string.Empty;

    public string Titular { get; set; } = string.Empty;

    // OJO: dinero siempre en decimal, nunca double (double redondea mal los centavos).
    public decimal Saldo { get; set; }

    // [Timestamp] en SQL Server crea una columna rowversion: la base le cambia el valor en cada UPDATE
    // y EF lo agrega al WHERE. Si alguien modificó la fila entre tu lectura y tu escritura, el UPDATE
    // afecta 0 filas y EF lanza DbUpdateConcurrencyException.
    // OJO: SQLite no cambia este valor solo; lo resuelve AppDbContext.ActualizarRowVersionSiEsSqlite().
    [Timestamp]
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();
}
