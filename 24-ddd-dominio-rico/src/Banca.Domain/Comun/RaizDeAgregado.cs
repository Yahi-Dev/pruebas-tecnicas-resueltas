// PARA USAR ESTE ARCHIVO
// Qué hace: la base de las raíces de agregado (aquí, Cuenta). Junta los domain events que pasan mientras se usa el
//           agregado; se publican DESPUÉS de guardar, no en el momento.
// Dónde va: Domain/Comun/
// VA CONECTADO CON: Api/Datos/BancaDbContext.cs (los junta en SaveChangesAsync, guarda y los publica).

namespace Banca.Domain.Comun;

public abstract class RaizDeAgregado
{
    private readonly List<IEventoDeDominio> _eventos = [];

    // No se guarda en la base: los eventos se publican y se descartan (Api/Datos/Configuraciones.cs lo deja escrito
    // con builder.Ignore(c => c.Eventos)).
    public IReadOnlyCollection<IEventoDeDominio> Eventos => _eventos;

    protected void Registrar(IEventoDeDominio evento) => _eventos.Add(evento);

    public void LimpiarEventos() => _eventos.Clear();
}
