// PARA USAR ESTE ARCHIVO
// Qué hace: el "antes" de S. Una sola clase calcula el estado de cuenta, lo formatea, lo envía por correo y lo guarda.
// Dónde va: no se copia; es el ejemplo de lo que NO hay que hacer (sirve para explicar el problema).
// Depende de: nada externo. El correo y la base de datos están simulados con Console.
// VA CONECTADO CON: Despues.cs de esta misma carpeta (la versión corregida).

using System.Globalization;
using System.Text;

namespace Solid.S.Antes;

public record Movimiento(DateTime FechaUtc, string Descripcion, decimal Monto);

public class EstadoCuentaService
{
    // OJO: este método tiene 4 razones para cambiar (cálculo, formato, correo y base de datos).
    // Si piden el estado en PDF o cambian el servidor de correo, se toca la misma clase que calcula el dinero,
    // y para probar el cálculo hay que tener SMTP y SQL Server disponibles.
    public string Generar(string numeroCuenta, string correoCliente, decimal saldoInicial, List<Movimiento> movimientos)
    {
        // 1) Calcula
        var creditos = movimientos.Where(m => m.Monto > 0).Sum(m => m.Monto);
        var debitos = movimientos.Where(m => m.Monto < 0).Sum(m => -m.Monto);
        var saldoFinal = saldoInicial + creditos - debitos;

        // 2) Formatea
        var texto = new StringBuilder();
        texto.AppendLine($"ESTADO DE CUENTA {numeroCuenta}");
        foreach (var m in movimientos)
            texto.AppendLine($"{m.FechaUtc:yyyy-MM-dd}  {m.Descripcion,-20} {m.Monto.ToString("N2", CultureInfo.InvariantCulture),12}");
        texto.AppendLine($"Saldo final: RD$ {saldoFinal.ToString("N2", CultureInfo.InvariantCulture)}");

        // 3) Guarda (en la vida real: new SqlConnection(...) + INSERT metido aquí mismo)
        Console.WriteLine($"    [SQL] INSERT INTO EstadosCuenta: cuenta {numeroCuenta}, saldo final {saldoFinal.ToString("N2", CultureInfo.InvariantCulture)}");

        // 4) Envía (en la vida real: new SmtpClient("smtp.banco.local").Send(...) metido aquí mismo)
        Console.WriteLine($"    [SMTP] Estado de cuenta enviado a {correoCliente}");

        return texto.ToString();
    }
}
