// PARA USAR ESTE ARCHIVO
// Qué hace: la entidad Cuenta con sus reglas: se abre con un depósito mínimo según el tipo, el monto de una operación
//           es positivo, el saldo nunca queda negativo y cada depósito o retiro deja su movimiento. El saldo no se
//           cambia desde afuera (private set): solo con Depositar y Retirar.
// Dónde va: Cuentas.Domain/Cuentas/
// Por qué aquí: son reglas del negocio. Se cumplen igual si la cuenta se usa desde la API, desde un job o desde un
//               test, y no dependen de la base ni de la web (este proyecto no tiene ni un paquete).
// OJO: nada de [Key], [Required] ni [Index] de EF Core aquí. Cómo se guarda la entidad lo dice Infrastructure
//      (Datos/Configuraciones). El test de Arquitectura/CapasTests.cs falla si Domain llega a usar EF Core.
// VA CONECTADO CON: Application/Cuentas/CuentaService.cs (la usa) e Infrastructure/Datos/Configuraciones (la guarda).
// En el proyecto 24 está la versión DDD completa: value object Dinero, Transferir y domain events.

using System.Globalization;
using Cuentas.Domain.Comun;

namespace Cuentas.Domain.Cuentas;

public class Cuenta
{
    // CAMBIA AQUÍ: el depósito mínimo para abrir cada tipo de cuenta.
    public const decimal MinimoAperturaAhorro = 500m;
    public const decimal MinimoAperturaCorriente = 1_000m;

    private readonly List<Movimiento> _movimientos = [];

    // Para EF Core, que la crea vacía al leer de la base. El código usa Abrir(...).
    private Cuenta()
    {
    }

    public int Id { get; private set; }
    public string Numero { get; private set; } = string.Empty;
    public string Titular { get; private set; } = string.Empty;
    public TipoCuenta Tipo { get; private set; }
    public decimal Saldo { get; private set; }
    public DateTime FechaApertura { get; private set; }
    public IReadOnlyCollection<Movimiento> Movimientos => _movimientos;

    // La única forma de crear una cuenta: si devuelve, la cuenta ya cumple sus reglas.
    public static Cuenta Abrir(string numero, string titular, TipoCuenta tipo, decimal depositoInicial, DateTime fecha)
    {
        var minimo = tipo == TipoCuenta.Corriente ? MinimoAperturaCorriente : MinimoAperturaAhorro;
        if (depositoInicial < minimo)
            throw new ReglaDeNegocioException(string.Create(CultureInfo.InvariantCulture,
                $"Una cuenta {tipo} se abre con al menos {minimo:N2}."));

        var cuenta = new Cuenta { Numero = numero, Titular = titular.Trim(), Tipo = tipo, FechaApertura = fecha };
        cuenta.Depositar(depositoInicial, fecha, "Depósito de apertura");
        return cuenta;
    }

    public Movimiento Depositar(decimal monto, DateTime fecha, string? descripcion = null)
    {
        ExigirMontoPositivo(monto);
        Saldo += monto;
        return Registrar(TipoMovimiento.Deposito, monto, fecha, descripcion);
    }

    public Movimiento Retirar(decimal monto, DateTime fecha, string? descripcion = null)
    {
        ExigirMontoPositivo(monto);

        // La regla más importante de la cuenta: el saldo no queda negativo.
        if (monto > Saldo)
            throw new ReglaDeNegocioException(string.Create(CultureInfo.InvariantCulture,
                $"Saldo insuficiente en la cuenta {Numero}. Disponible: {Saldo:N2}, solicitado: {monto:N2}."));

        Saldo -= monto;
        return Registrar(TipoMovimiento.Retiro, monto, fecha, descripcion);
    }

    // OJO: Application ya revisa que el monto sea positivo (400). Esto es la última defensa: si alguien llama a la
    //      entidad sin pasar por el validador, la regla igual se cumple.
    private static void ExigirMontoPositivo(decimal monto)
    {
        if (monto <= 0)
            throw new ReglaDeNegocioException("El monto tiene que ser mayor que cero.");
    }

    private Movimiento Registrar(TipoMovimiento tipo, decimal monto, DateTime fecha, string? descripcion)
    {
        var movimiento = new Movimiento(tipo, monto, Saldo, fecha, descripcion);
        _movimientos.Add(movimiento);
        return movimiento;
    }
}
