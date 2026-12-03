namespace ClientesMvc.Models;

// Lo que necesita la vista Index: la página de clientes, el texto buscado y los datos para los botones de páginas.
public class ClientesIndexViewModel
{
    public List<Cliente> Clientes { get; init; } = [];

    public string? Buscar { get; init; }

    public int Pagina { get; init; }

    public int TotalPaginas { get; init; }

    public int TotalClientes { get; init; }

    public bool HayAnterior => Pagina > 1;

    public bool HaySiguiente => Pagina < TotalPaginas;
}
