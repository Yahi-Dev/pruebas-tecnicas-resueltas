// PARA USAR ESTE ARCHIVO
// Qué hace: cruza los movimientos del banco con los registros internos y clasifica cada uno: conciliado, diferencia de
//           monto, solo en el banco, solo en los registros o duplicado. No lee ni escribe archivos: recibe listas, así
//           se prueba sin disco y sirve igual si los datos vienen de una base o de una API.
// Dónde va: raíz del proyecto.
// Depende de: Movimiento.cs.
// VA CONECTADO CON: Program.cs (lo llama) y ReporteCsv.cs (escribe el resultado).

using System.Globalization;

namespace Conciliacion;

public static class Conciliador
{
    // CAMBIA AQUÍ: cuántos días de diferencia se aceptan al cruzar por monto cuando no hay referencia.
    public const int ToleranciaDiasPorDefecto = 3;

    public static ResultadoConciliacion Conciliar(
        IReadOnlyList<Movimiento> banco, IReadOnlyList<Movimiento> registros, int toleranciaDias = ToleranciaDiasPorDefecto)
    {
        var partidas = new List<Partida>();

        // PASO 1: duplicados. Si una referencia se repite en el mismo archivo, la primera participa y las demás se
        // reportan aparte (un depósito cargado dos veces no debe "conciliar" con nada).
        // SIN ESTO NO FUNCIONA: el ToDictionary del PASO 2 lanza "An item with the same key has already been added.
        // Key: DEP-1003" con la primera referencia repetida.
        var (bancoUnico, duplicadosBanco) = SepararDuplicados(banco);
        var (registrosUnicos, duplicadosRegistros) = SepararDuplicados(registros);
        partidas.AddRange(duplicadosBanco.Select(b =>
            new Partida(EstadoPartida.Duplicada, b, null, b.Monto, "Referencia repetida en el extracto del banco.")));
        partidas.AddRange(duplicadosRegistros.Select(r =>
            new Partida(EstadoPartida.Duplicada, null, r, -r.Monto, "Referencia repetida en los registros internos.")));

        // PASO 2: cruce por referencia con un diccionario: O(n + m). Comparar todos contra todos con dos ciclos sería
        // O(n × m): con 100,000 movimientos de cada lado, 10,000 millones de comparaciones.
        var registrosPorReferencia = registrosUnicos
            .Where(r => r.TieneReferencia)
            .ToDictionary(r => r.Referencia, StringComparer.OrdinalIgnoreCase);

        var pendientesBanco = new List<Movimiento>();
        foreach (var b in bancoUnico)
        {
            // Remove devuelve el registro y lo saca del diccionario: lo que quede al final no tuvo pareja.
            if (b.TieneReferencia && registrosPorReferencia.Remove(b.Referencia, out var r))
            {
                partidas.Add(b.Monto == r.Monto
                    ? new Partida(EstadoPartida.Conciliada, b, r, 0m, NotaDeFechas(b, r))
                    : new Partida(EstadoPartida.DiferenciaDeMonto, b, r, b.Monto - r.Monto,
                        $"Banco {Texto(b.Monto)} y registros {Texto(r.Monto)}."));
            }
            else
            {
                pendientesBanco.Add(b);
            }
        }

        var pendientesRegistros = registrosUnicos
            .Where(r => !r.TieneReferencia)
            .Concat(registrosPorReferencia.Values)
            .OrderBy(r => r.Linea)
            .ToList();

        // PASO 3: lo que no cruzó por referencia, por monto igual y fecha cercana; si hay varios candidatos, gana el de
        // fecha más cercana. Queda marcado para que una persona lo revise.
        // OJO: este paso compara pendientes contra pendientes (O(p × q)); está bien porque después del paso 2 quedan pocos.
        foreach (var b in pendientesBanco.ToList())
        {
            var candidato = pendientesRegistros
                .Where(r => r.Monto == b.Monto && DiasEntre(b, r) <= toleranciaDias)
                .OrderBy(r => DiasEntre(b, r))
                .FirstOrDefault();

            if (candidato is null)
                continue;

            partidas.Add(new Partida(EstadoPartida.ConciliadaSinReferencia, b, candidato, 0m,
                "Mismo monto y fecha cercana, sin referencia que coincida: revisar."));
            pendientesBanco.Remove(b);
            pendientesRegistros.Remove(candidato);
        }

        // PASO 4: lo que sobra de cada lado.
        partidas.AddRange(pendientesBanco.Select(b =>
            new Partida(EstadoPartida.SoloEnBanco, b, null, b.Monto, "No está en los registros internos.")));
        partidas.AddRange(pendientesRegistros.Select(r =>
            new Partida(EstadoPartida.SoloEnRegistros, null, r, -r.Monto, "No aparece en el extracto del banco.")));

        return new ResultadoConciliacion(
            partidas.OrderBy(p => p.Estado).ThenBy(p => p.Fecha).ThenBy(p => p.Referencia, StringComparer.Ordinal).ToList(),
            banco.Sum(m => m.Monto),
            registros.Sum(m => m.Monto));
    }

    private static (List<Movimiento> Unicos, List<Movimiento> Duplicados) SepararDuplicados(IEnumerable<Movimiento> movimientos)
    {
        var vistas = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var unicos = new List<Movimiento>();
        var duplicados = new List<Movimiento>();

        foreach (var m in movimientos)
        {
            // HashSet.Add devuelve false si la referencia ya estaba. Sin referencia no se puede saber si es duplicado.
            if (!m.TieneReferencia || vistas.Add(m.Referencia))
                unicos.Add(m);
            else
                duplicados.Add(m);
        }

        return (unicos, duplicados);
    }

    private static int DiasEntre(Movimiento a, Movimiento b) => Math.Abs(a.Fecha.DayNumber - b.Fecha.DayNumber);

    private static string NotaDeFechas(Movimiento banco, Movimiento registro) =>
        DiasEntre(banco, registro) switch
        {
            0 => "",
            1 => "Fechas con 1 día de diferencia.",
            var dias => $"Fechas con {dias} días de diferencia."
        };

    private static string Texto(decimal monto) => monto.ToString("N2", CultureInfo.InvariantCulture);
}
