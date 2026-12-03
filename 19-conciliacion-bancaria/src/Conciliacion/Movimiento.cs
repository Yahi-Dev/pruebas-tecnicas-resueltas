// PARA USAR ESTE ARCHIVO
// Qué hace: los tipos de la conciliación: un movimiento leído de un archivo, una partida del resultado (qué pasó con
//           cada movimiento) y el resultado completo con sus totales.
// Dónde va: raíz del proyecto (o una carpeta Modelos/).
// Depende de: nada.

namespace Conciliacion;

// Monto con signo, visto desde la empresa: + entra dinero a la cuenta, - sale.
public record Movimiento(int Linea, DateOnly Fecha, string Referencia, string Descripcion, decimal Monto)
{
    public bool TieneReferencia => !string.IsNullOrWhiteSpace(Referencia);
}

public record ErrorLectura(int Linea, string Motivo, string Contenido);

public record LecturaCsv(List<Movimiento> Movimientos, List<ErrorLectura> Errores);

// El orden de los valores es el orden en que salen en el reporte.
public enum EstadoPartida
{
    Conciliada,                // misma referencia y mismo monto
    ConciliadaSinReferencia,   // mismo monto y fecha cercana, pero sin referencia que coincida: revisar
    DiferenciaDeMonto,         // misma referencia y montos distintos
    SoloEnBanco,               // el banco lo tiene y los registros no: comisiones, intereses, depósitos sin identificar
    SoloEnRegistros,           // los registros lo tienen y el banco no: cheques y depósitos en tránsito
    Duplicada                  // la referencia se repite en el mismo archivo
}

// Diferencia = cuánto aporta la partida a (total banco - total registros). Las conciliadas aportan 0, así que la suma
// de todas las diferencias tiene que dar exactamente la diferencia entre los dos totales.
public record Partida(EstadoPartida Estado, Movimiento? Banco, Movimiento? Registro, decimal Diferencia, string Detalle)
{
    public string Referencia => Banco is { TieneReferencia: true } ? Banco.Referencia : Registro?.Referencia ?? "";

    public DateOnly Fecha => Banco?.Fecha ?? Registro!.Fecha;
}

public record ResultadoConciliacion(IReadOnlyList<Partida> Partidas, decimal TotalBanco, decimal TotalRegistros)
{
    public decimal DiferenciaTotal => TotalBanco - TotalRegistros;

    // La prueba de que no se perdió ningún movimiento en el camino.
    public bool Cuadra => Partidas.Sum(p => p.Diferencia) == DiferenciaTotal;

    public bool TodoConciliado => Partidas.All(p => p.Estado == EstadoPartida.Conciliada);

    public IReadOnlyList<ResumenEstado> Resumen() =>
        Partidas.GroupBy(p => p.Estado)
                .OrderBy(g => g.Key)
                .Select(g => new ResumenEstado(g.Key, g.Count(), g.Sum(p => p.Diferencia)))
                .ToList();
}

public record ResumenEstado(EstadoPartida Estado, int Cantidad, decimal Diferencia);
