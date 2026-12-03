// PARA USAR ESTE ARCHIVO
// Qué hace: la fila de dbo.Cuentas (Cuenta) y lo que reciben los endpoints (requests con validación).
// Dónde va: Datos/
// Depende de: nada.

using System.ComponentModel.DataAnnotations;

namespace CuentasSql.Api.Datos;

public enum TipoCuenta { Ahorro, Corriente }

// Clase con propiedades y no record posicional: Dapper llena las propiedades por nombre de columna, y ADO.NET la arma
// a mano en CuentasRepositorioAdo.Leer.
// OJO: los nombres de las propiedades tienen que coincidir con los de las columnas del SELECT (o usar alias con AS).
public class Cuenta
{
    public int Id { get; init; }
    public string NumeroCuenta { get; init; } = "";
    public string Titular { get; init; } = "";
    public TipoCuenta Tipo { get; init; }
    public decimal Saldo { get; init; }
    public bool Activa { get; init; }
    public DateTime FechaCreacion { get; init; }
}

public record CrearCuentaRequest(
    [Required, StringLength(20, MinimumLength = 10), RegularExpression("^[0-9]+$", ErrorMessage = "Solo dígitos.")] string NumeroCuenta,
    [Required, StringLength(100)] string Titular,
    [EnumDataType(typeof(TipoCuenta))] TipoCuenta Tipo,
    [Range(0, 999_999_999)] decimal SaldoInicial);

public record ActualizarCuentaRequest(
    [Required, StringLength(100)] string Titular,
    [EnumDataType(typeof(TipoCuenta))] TipoCuenta Tipo,
    bool Activa);

// UsarProcedimiento = true: la hace sp_Transferir; false: la transacción se maneja desde C#.
public record TransferenciaRequest(
    [Range(1, int.MaxValue)] int OrigenId,
    [Range(1, int.MaxValue)] int DestinoId,
    [Range(0.01, 1_000_000)] decimal Monto,
    bool UsarProcedimiento = false);

public record TransferenciaResponse(Cuenta Origen, Cuenta Destino);
