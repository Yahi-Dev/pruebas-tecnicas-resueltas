// PARA USAR ESTE ARCHIVO
// Qué hace: parte una línea CSV en campos respetando las comillas ("Pago, servicios" es UN campo y "" es una
//           comilla dentro del texto) y escapa un campo para escribirlo. Sin librerías.
// Dónde va: cualquier proyecto (Infrastructure/ o Comun/); no depende de nada.
// Depende de: nada.
// Uso: if (LectorCsv.TryDividir(linea, out var campos)) { ... campos[0] ... }

using System.Text;

namespace ProcesadorCsv;

public static class LectorCsv
{
    // CAMBIA AQUÍ: ';' si el archivo viene de un Excel con configuración regional en español de España.
    public const char Separador = ',';

    // Devuelve false si una comilla quedó abierta (la línea está mal o el campo seguía en la línea siguiente).
    // OJO: split(',') NO sirve: "Pago, servicios" saldría como dos campos y el conteo de columnas no cuadraría.
    public static bool TryDividir(string linea, out List<string> campos)
    {
        campos = [];
        var actual = new StringBuilder();
        var entreComillas = false;

        for (var i = 0; i < linea.Length; i++)
        {
            var c = linea[i];
            if (entreComillas)
            {
                if (c != '"')
                    actual.Append(c);                     // dentro de comillas la coma es texto
                else if (i + 1 < linea.Length && linea[i + 1] == '"')
                {
                    actual.Append('"');                   // "" dentro de comillas = una comilla
                    i++;
                }
                else
                    entreComillas = false;                // comilla que cierra
            }
            else if (c == '"')
                entreComillas = true;                     // comilla que abre
            else if (c == Separador)
            {
                campos.Add(actual.ToString());            // fin del campo
                actual.Clear();
            }
            else
                actual.Append(c);
        }

        campos.Add(actual.ToString());                    // el último campo no termina en coma
        return !entreComillas;
    }

    // Para escribir: si el valor trae coma, comillas o saltos de línea, va entre comillas y las comillas se duplican.
    public static string Escapar(string valor) =>
        valor.IndexOfAny([Separador, '"', '\r', '\n']) >= 0
            ? $"\"{valor.Replace("\"", "\"\"")}\""
            : valor;
}
