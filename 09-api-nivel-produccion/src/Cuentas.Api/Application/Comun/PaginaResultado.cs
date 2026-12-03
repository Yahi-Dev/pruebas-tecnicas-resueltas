namespace Cuentas.Api.Application.Comun;

// Respuesta paginada. JSON: { items, pagina, tamanoPagina, totalRegistros, totalPaginas }.
// OJO: el front (proyecto 30) lee estos nombres tal cual; si los cambias, cambia también el front.
public sealed record PaginaResultado<T>(
    IReadOnlyList<T> Items,
    int Pagina,
    int TamanoPagina,
    int TotalRegistros,
    int TotalPaginas)
{
    public static PaginaResultado<T> Crear(IReadOnlyList<T> items, int pagina, int tamanoPagina, int totalRegistros) =>
        new(items, pagina, tamanoPagina, totalRegistros, (int)Math.Ceiling(totalRegistros / (double)tamanoPagina));
}
