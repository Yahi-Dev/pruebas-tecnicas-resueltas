// PARA USAR ESTE ARCHIVO
// Qué hace: el "después" de S. Cada clase tiene UNA razón para cambiar: calcular, formatear, notificar o guardar.
//           EstadoCuentaService ya no hace el trabajo: solo coordina a las otras cuatro.
// Dónde va: en capas se reparte así: Domain/ (Movimiento, EstadoCuenta), Application/EstadosCuenta/
//           (calculador, formateador, interfaces y servicio) e Infrastructure/ (correo y repositorio).
// Depende de: nada externo. Correo y base de datos simulados con Console.
// Registrar: builder.Services.AddScoped<CalculadorEstadoCuenta>();
//            builder.Services.AddScoped<IFormateadorEstadoCuenta, FormateadorEstadoCuentaTexto>();
//            builder.Services.AddScoped<INotificadorEstadoCuenta, CorreoEstadoCuentaNotificador>();
//            builder.Services.AddScoped<IEstadoCuentaRepository, SqlEstadoCuentaRepository>();
//            builder.Services.AddScoped<EstadoCuentaService>();

using System.Globalization;
using System.Text;

namespace Solid.S.Despues;

public record Movimiento(DateTime FechaUtc, string Descripcion, decimal Monto);

public record EstadoCuenta(
    string NumeroCuenta,
    decimal SaldoInicial,
    decimal TotalCreditos,
    decimal TotalDebitos,
    decimal SaldoFinal,
    IReadOnlyList<Movimiento> Movimientos);

// 1) Solo calcula. Lógica pura: se prueba sin correo ni base de datos.
// OJO: no lleva interfaz a propósito; no toca nada externo, así que en los tests se usa la clase real.
public class CalculadorEstadoCuenta
{
    public EstadoCuenta Calcular(string numeroCuenta, decimal saldoInicial, IReadOnlyList<Movimiento> movimientos)
    {
        var creditos = movimientos.Where(m => m.Monto > 0).Sum(m => m.Monto);
        var debitos = movimientos.Where(m => m.Monto < 0).Sum(m => -m.Monto);

        return new EstadoCuenta(numeroCuenta, saldoInicial, creditos, debitos, saldoInicial + creditos - debitos, movimientos);
    }
}

// 2) Solo formatea. Si mañana piden PDF, se crea otra clase con esta interfaz y lo demás no se toca.
public interface IFormateadorEstadoCuenta
{
    string Formatear(EstadoCuenta estado);
}

public class FormateadorEstadoCuentaTexto : IFormateadorEstadoCuenta
{
    public string Formatear(EstadoCuenta estado)
    {
        var texto = new StringBuilder();
        texto.AppendLine($"ESTADO DE CUENTA {estado.NumeroCuenta}");
        foreach (var m in estado.Movimientos)
            texto.AppendLine($"{m.FechaUtc:yyyy-MM-dd}  {m.Descripcion,-20} {Dinero(m.Monto),12}");
        texto.AppendLine($"Saldo final: RD$ {Dinero(estado.SaldoFinal)}");
        return texto.ToString();
    }

    // OJO: InvariantCulture para que el monto salga siempre como 1,700.00 sin importar la configuración regional del servidor.
    private static string Dinero(decimal monto) => monto.ToString("N2", CultureInfo.InvariantCulture);
}

// 3) Solo notifica.
public interface INotificadorEstadoCuenta
{
    void Enviar(string correoDestino, string contenido);
}

public class CorreoEstadoCuentaNotificador : INotificadorEstadoCuenta
{
    // CAMBIA AQUÍ: aquí va el SmtpClient o el proveedor de correo real.
    public void Enviar(string correoDestino, string contenido) =>
        Console.WriteLine($"    [SMTP] Estado de cuenta enviado a {correoDestino}");
}

// 4) Solo guarda.
public interface IEstadoCuentaRepository
{
    void Guardar(EstadoCuenta estado);
}

public class SqlEstadoCuentaRepository : IEstadoCuentaRepository
{
    // CAMBIA AQUÍ: aquí va EF Core o Dapper (recibe AppDbContext por constructor y hace Add + SaveChanges).
    public void Guardar(EstadoCuenta estado) =>
        Console.WriteLine($"    [SQL] INSERT INTO EstadosCuenta: cuenta {estado.NumeroCuenta}, saldo final {estado.SaldoFinal.ToString("N2", CultureInfo.InvariantCulture)}");
}

// Orquestador: decide el orden de los pasos, pero el trabajo lo hace cada pieza.
public class EstadoCuentaService
{
    private readonly CalculadorEstadoCuenta _calculador;
    private readonly IFormateadorEstadoCuenta _formateador;
    private readonly INotificadorEstadoCuenta _notificador;
    private readonly IEstadoCuentaRepository _repositorio;

    public EstadoCuentaService(
        CalculadorEstadoCuenta calculador,
        IFormateadorEstadoCuenta formateador,
        INotificadorEstadoCuenta notificador,
        IEstadoCuentaRepository repositorio)
    {
        _calculador = calculador;
        _formateador = formateador;
        _notificador = notificador;
        _repositorio = repositorio;
    }

    public EstadoCuenta Generar(string numeroCuenta, string correoCliente, decimal saldoInicial, IReadOnlyList<Movimiento> movimientos)
    {
        // PASO 1: calcular
        var estado = _calculador.Calcular(numeroCuenta, saldoInicial, movimientos);

        // PASO 2: guardar primero; si el correo falla, el estado ya quedó registrado
        _repositorio.Guardar(estado);

        // PASO 3: formatear y enviar
        _notificador.Enviar(correoCliente, _formateador.Formatear(estado));

        return estado;
    }
}
