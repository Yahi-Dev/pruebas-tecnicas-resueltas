// PARA USAR ESTE ARCHIVO
// Qué hace: entidad Cuenta (una fila de la tabla Cuentas). Solo cambia con Abrir() y Actualizar().
// Dónde va: Domain/
// Depende de: TipoCuenta.
// VA CONECTADO CON: Infrastructure/AppDbContext.cs (DbSet<Cuenta> y su configuración).

namespace Cuentas.Api.Domain;

public class Cuenta
{
    public int Id { get; private set; }
    public string NumeroCuenta { get; private set; } = string.Empty;
    public string Titular { get; private set; } = string.Empty;
    public TipoCuenta Tipo { get; private set; }
    public decimal Saldo { get; private set; }
    public bool Activa { get; private set; }
    public DateTime FechaCreacion { get; private set; }

    // OJO: constructor privado. EF Core lo usa al leer de la BD; desde fuera se crea con Cuenta.Abrir(...).
    private Cuenta() { }

    public static Cuenta Abrir(string numeroCuenta, string titular, TipoCuenta tipo, decimal saldoInicial) => new()
    {
        NumeroCuenta = numeroCuenta,
        Titular = titular,
        Tipo = tipo,
        Saldo = saldoInicial,
        Activa = true,
        FechaCreacion = DateTime.UtcNow
    };

    // El saldo NO se toca aquí: solo cambia con depósitos/retiros (fuera del alcance de esta API).
    public void Actualizar(string titular, TipoCuenta tipo, bool activa)
    {
        Titular = titular;
        Tipo = tipo;
        Activa = activa;
    }
}
