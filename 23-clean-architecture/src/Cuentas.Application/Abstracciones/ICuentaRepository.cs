// PARA USAR ESTE ARCHIVO
// Qué hace: lo que los casos de uso necesitan de la base, como interfaz. Application dice QUÉ necesita;
//           Infrastructure (CuentaRepository) dice CÓMO, con EF Core.
// Dónde va: Cuentas.Application/Abstracciones/
// Por qué aquí y no en Infrastructure: es la inversión de dependencias. Si la interfaz viviera junto a EF Core,
//           Application tendría que referenciar a Infrastructure y la flecha apuntaría hacia afuera.
// VA CONECTADO CON: Cuentas.Infrastructure/Repositorios/CuentaRepository.cs (la implementación).

using Cuentas.Domain.Cuentas;

namespace Cuentas.Application.Abstracciones;

public interface ICuentaRepository
{
    // Para cambiarla: viene sin movimientos (los nuevos se agregan igual y se guardan).
    Task<Cuenta?> ObtenerAsync(int id, CancellationToken ct = default);

    // Para mostrarla: solo lectura, con los últimos movimientos.
    Task<Cuenta?> ObtenerConUltimosMovimientosAsync(int id, int cantidad, CancellationToken ct = default);

    Task<string?> UltimoNumeroAsync(CancellationToken ct = default);

    Task<(IReadOnlyList<Cuenta> Cuentas, int Total)> ListarAsync(string? titular, int pagina, int tamanoPagina,
        CancellationToken ct = default);

    void Agregar(Cuenta cuenta);

    Task GuardarCambiosAsync(CancellationToken ct = default);
}
