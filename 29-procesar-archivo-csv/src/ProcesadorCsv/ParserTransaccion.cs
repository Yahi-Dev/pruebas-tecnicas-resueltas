// PARA USAR ESTE ARCHIVO
// Qué hace: convierte una línea "Fecha,Cuenta,Tipo,Monto,Descripcion" en una Transaccion, o dice por qué no:
//           campos de menos o de más, comillas sin cerrar, fecha inválida, cuenta vacía, tipo desconocido,
//           monto no numérico, monto negativo o cero, línea vacía.
// Dónde va: junto a LectorCsv.cs.
// Depende de: LectorCsv (TryDividir).
// VA CONECTADO CON: ProcesadorTransacciones.Procesar, que lo llama una vez por línea.

using System.Diagnostics.CodeAnalysis;
using System.Globalization;

namespace ProcesadorCsv;

public enum TipoTransaccion
{
    Deposito,
    Retiro
}

public sealed record Transaccion(DateTime Fecha, string Cuenta, TipoTransaccion Tipo, decimal Monto, string Descripcion);

public static class ParserTransaccion
{
    // CAMBIA AQUÍ: el encabezado y el orden de las columnas de tu archivo.
    public const string Encabezado = "Fecha,Cuenta,Tipo,Monto,Descripcion";
    private const int CantidadCampos = 5;

    // true + transaccion si la línea es buena; false + motivo si no. Se informa el PRIMER problema de la línea.
    public static bool TryParsear(string linea, [NotNullWhen(true)] out Transaccion? transaccion, [NotNullWhen(false)] out string? motivo)
    {
        transaccion = null;

        // PASO 1: línea vacía y comillas.
        if (string.IsNullOrWhiteSpace(linea))
            return Fallar("Línea vacía.", out motivo);
        if (!LectorCsv.TryDividir(linea, out var campos))
            return Fallar("Comillas sin cerrar.", out motivo);

        // PASO 2: cantidad de columnas.
        if (campos.Count != CantidadCampos)
            return Fallar($"Se esperaban {CantidadCampos} campos y llegaron {campos.Count}.", out motivo);

        // PASO 3: fecha exacta yyyy-MM-dd. OJO: InvariantCulture para que no dependa de la configuración del equipo.
        var textoFecha = campos[0].Trim();
        if (!DateTime.TryParseExact(textoFecha, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var fecha))
            return Fallar($"Fecha inválida: '{textoFecha}' (formato yyyy-MM-dd).", out motivo);

        // PASO 4: cuenta y tipo.
        var cuenta = campos[1].Trim();
        if (cuenta.Length == 0)
            return Fallar("La cuenta es obligatoria.", out motivo);

        // OJO: Enum.TryParse("5", out tipo) devuelve true con un valor que no existe; por eso el switch.
        var textoTipo = campos[2].Trim();
        TipoTransaccion? tipo = textoTipo.ToLowerInvariant() switch
        {
            "deposito" or "depósito" => TipoTransaccion.Deposito,
            "retiro" => TipoTransaccion.Retiro,
            _ => null
        };
        if (tipo is null)
            return Fallar($"Tipo desconocido: '{textoTipo}' (se espera Deposito o Retiro).", out motivo);

        // PASO 5: monto con punto decimal y mayor que cero.
        // OJO: con NumberStyles.Number (el de por defecto) la coma es separador de miles y "1500,50" se lee
        //      como 150050. Aquí solo se permiten signo y punto decimal: "1500,50" se rechaza.
        var textoMonto = campos[3].Trim();
        if (!decimal.TryParse(textoMonto, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var monto))
            return Fallar($"Monto no numérico: '{textoMonto}'.", out motivo);
        if (monto <= 0)
            return Fallar($"El monto debe ser mayor que cero (llegó {textoMonto}).", out motivo);

        transaccion = new Transaccion(fecha, cuenta, tipo.Value, monto, campos[4].Trim());
        motivo = null;
        return true;
    }

    private static bool Fallar(string mensaje, out string motivo)
    {
        motivo = mensaje;
        return false;
    }
}
