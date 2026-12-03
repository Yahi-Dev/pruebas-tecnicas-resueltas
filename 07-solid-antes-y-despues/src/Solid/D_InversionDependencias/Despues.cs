// PARA USAR ESTE ARCHIVO
// Qué hace: el "después" de D. TransferenciaService depende de abstracciones (ICuentaRepository, INotificador)
//           que recibe por constructor. Qué implementación se usa lo decide el registro en el contenedor de DI.
// Dónde va: Cuenta en Domain/; interfaces y TransferenciaService en Application/Transferencias/;
//           SqlCuentaRepository y SmtpNotificador en Infrastructure/; AddTransferencias junto a Program.cs o en Infrastructure/.
// Depende de: Microsoft.Extensions.DependencyInjection (ya viene con ASP.NET Core; en consola, con Microsoft.Extensions.Hosting).
// Registrar: builder.Services.AddTransferencias(); en Program.cs (o las tres líneas AddScoped de abajo).

using Microsoft.Extensions.DependencyInjection;

namespace Solid.D.Despues;

public class Cuenta
{
    public required string Numero { get; init; }
    public required string CorreoTitular { get; init; }
    public decimal Saldo { get; set; }
}

// Las abstracciones las define la capa de negocio (lo que ELLA necesita), no la de infraestructura.
public interface ICuentaRepository
{
    Cuenta? ObtenerPorNumero(string numeroCuenta);
    void Actualizar(Cuenta cuenta);
}

public interface INotificador
{
    void Enviar(string destino, string mensaje);
}

public class TransferenciaService
{
    private readonly ICuentaRepository _repositorio;
    private readonly INotificador _notificador;

    // No sabe (ni le importa) si recibe SQL Server, memoria, SMTP, SMS o un mock de Moq.
    public TransferenciaService(ICuentaRepository repositorio, INotificador notificador)
    {
        _repositorio = repositorio;
        _notificador = notificador;
    }

    public void Transferir(string numeroOrigen, string numeroDestino, decimal monto)
    {
        // PASO 1: validar el monto
        if (monto <= 0)
            throw new ArgumentOutOfRangeException(nameof(monto), "El monto debe ser mayor que cero.");

        // PASO 2: cargar las cuentas y validar fondos
        var origen = _repositorio.ObtenerPorNumero(numeroOrigen)
            ?? throw new InvalidOperationException($"La cuenta {numeroOrigen} no existe.");
        var destino = _repositorio.ObtenerPorNumero(numeroDestino)
            ?? throw new InvalidOperationException($"La cuenta {numeroDestino} no existe.");

        if (origen.Saldo < monto)
            throw new InvalidOperationException($"Fondos insuficientes en la cuenta {numeroOrigen}.");

        // PASO 3: mover el dinero y guardar
        // OJO: con base de datos real, envuelve los dos Actualizar en una transacción (todo o nada).
        origen.Saldo -= monto;
        destino.Saldo += monto;
        _repositorio.Actualizar(origen);
        _repositorio.Actualizar(destino);

        // PASO 4: avisar al titular de la cuenta origen
        _notificador.Enviar(origen.CorreoTitular, $"Transferiste RD$ {monto:N2} a la cuenta {numeroDestino}.");
    }
}

// ----- Detalles (infraestructura): se cambian sin tocar TransferenciaService. -----

public class SqlCuentaRepository : ICuentaRepository
{
    // Simula la tabla Cuentas para que la demo corra sin SQL Server.
    // CAMBIA AQUÍ: en real recibe AppDbContext por constructor y usa _db.Cuentas.FirstOrDefault(...) y _db.SaveChanges().
    private static readonly Dictionary<string, Cuenta> Tabla = new()
    {
        ["001-0001"] = new Cuenta { Numero = "001-0001", CorreoTitular = "ana.perez@correo.com", Saldo = 10_000m },
        ["001-0002"] = new Cuenta { Numero = "001-0002", CorreoTitular = "luis.gomez@correo.com", Saldo = 2_500m },
    };

    public Cuenta? ObtenerPorNumero(string numeroCuenta) => Tabla.GetValueOrDefault(numeroCuenta);

    public void Actualizar(Cuenta cuenta)
    {
        Tabla[cuenta.Numero] = cuenta;
        Console.WriteLine($"    [SQL] UPDATE Cuentas SET Saldo = {cuenta.Saldo:N2} WHERE Numero = '{cuenta.Numero}'");
    }
}

public class SmtpNotificador : INotificador
{
    // CAMBIA AQUÍ: aquí va el SmtpClient o el proveedor de correo real.
    public void Enviar(string destino, string mensaje) =>
        Console.WriteLine($"    [SMTP] Para {destino}: {mensaje}");
}

// Ejemplo de registro en DI. En una Web API se llama igual: builder.Services.AddTransferencias();
public static class RegistroTransferencias
{
    // SIN ESTO NO FUNCIONA: si falta un AddScoped, al pedir TransferenciaService sale
    // "Unable to resolve service for type 'Solid.D.Despues.INotificador' while attempting to activate 'Solid.D.Despues.TransferenciaService'."
    public static IServiceCollection AddTransferencias(this IServiceCollection services)
    {
        services.AddScoped<ICuentaRepository, SqlCuentaRepository>();
        // CAMBIA AQUÍ: para mandar SMS en vez de correo se cambia solo esta línea (ej. AddScoped<INotificador, SmsNotificador>()).
        services.AddScoped<INotificador, SmtpNotificador>();
        services.AddScoped<TransferenciaService>();
        return services;
    }
}
