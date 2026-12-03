// PARA USAR ESTE ARCHIVO
// Qué hace: los casos de uso de cuentas. Cada uno sigue el mismo camino: valida el formato, busca, le pide al dominio
//           que haga el cambio, guarda y devuelve un DTO.
// Dónde va: Cuentas.Application/Cuentas/
// Por qué aquí: orquesta, pero no decide reglas (eso es de Cuenta) ni sabe cómo se guarda (eso es de
//               ICuentaRepository). No devuelve IActionResult ni status codes: no sabe que existe HTTP.
// Registrar: lo hace AddApplication() (DependencyInjection.cs de esta capa).
// VA CONECTADO CON: Api/Controllers/CuentasController.cs (lo llama) y Abstracciones/ICuentaRepository.cs.

using System.Globalization;
using Cuentas.Application.Abstracciones;
using Cuentas.Application.Comun;
using Cuentas.Domain.Cuentas;
using FluentValidation;

namespace Cuentas.Application.Cuentas;

public interface ICuentaService
{
    Task<PaginaDto<CuentaDto>> ListarAsync(string? titular, int pagina, int tamanoPagina, CancellationToken ct = default);

    Task<CuentaDetalleDto> ObtenerAsync(int id, CancellationToken ct = default);

    Task<CuentaDto> AbrirAsync(AbrirCuentaDto datos, CancellationToken ct = default);

    Task<CuentaDto> DepositarAsync(int id, OperacionDto datos, CancellationToken ct = default);

    Task<CuentaDto> RetirarAsync(int id, OperacionDto datos, CancellationToken ct = default);
}

public class CuentaService(
    ICuentaRepository repositorio,
    IValidator<AbrirCuentaDto> validadorApertura,
    IValidator<OperacionDto> validadorOperacion,
    TimeProvider reloj) : ICuentaService
{
    public const int MovimientosEnDetalle = 10;
    public const int TamanoPaginaMaximo = 100;

    public async Task<PaginaDto<CuentaDto>> ListarAsync(string? titular, int pagina, int tamanoPagina, CancellationToken ct = default)
    {
        // Fuera de rango no es un error: se ajusta (página 0 -> 1, 500 por página -> 100).
        pagina = Math.Max(pagina, 1);
        tamanoPagina = Math.Clamp(tamanoPagina, 1, TamanoPaginaMaximo);

        var (cuentas, total) = await repositorio.ListarAsync(titular, pagina, tamanoPagina, ct);
        return new PaginaDto<CuentaDto>(cuentas.Select(CuentaDto.Desde).ToList(), total, pagina, tamanoPagina);
    }

    public async Task<CuentaDetalleDto> ObtenerAsync(int id, CancellationToken ct = default)
    {
        var cuenta = await repositorio.ObtenerConUltimosMovimientosAsync(id, MovimientosEnDetalle, ct) ?? throw NoExiste(id);
        return CuentaDetalleDto.Desde(cuenta);
    }

    public async Task<CuentaDto> AbrirAsync(AbrirCuentaDto datos, CancellationToken ct = default)
    {
        // PASO 1: formato. Si falla: ValidationException -> 400 con un error por campo.
        await validadorApertura.ValidateAndThrowAsync(datos, ct);

        // PASO 2: el dominio crea la cuenta con sus reglas. Si falla: ReglaDeNegocioException -> 422.
        var cuenta = Cuenta.Abrir(await SiguienteNumeroAsync(ct), datos.Titular, datos.Tipo, datos.DepositoInicial, Ahora());

        // PASO 3: guardar y devolver el DTO (nunca la entidad).
        repositorio.Agregar(cuenta);
        await repositorio.GuardarCambiosAsync(ct);
        return CuentaDto.Desde(cuenta);
    }

    public async Task<CuentaDto> DepositarAsync(int id, OperacionDto datos, CancellationToken ct = default)
    {
        await validadorOperacion.ValidateAndThrowAsync(datos, ct);
        var cuenta = await repositorio.ObtenerAsync(id, ct) ?? throw NoExiste(id);

        cuenta.Depositar(datos.Monto, Ahora(), datos.Descripcion);

        await repositorio.GuardarCambiosAsync(ct);
        return CuentaDto.Desde(cuenta);
    }

    public async Task<CuentaDto> RetirarAsync(int id, OperacionDto datos, CancellationToken ct = default)
    {
        await validadorOperacion.ValidateAndThrowAsync(datos, ct);
        var cuenta = await repositorio.ObtenerAsync(id, ct) ?? throw NoExiste(id);

        // Si no alcanza el saldo, Cuenta lanza ReglaDeNegocioException y no se guarda nada.
        cuenta.Retirar(datos.Monto, Ahora(), datos.Descripcion);

        await repositorio.GuardarCambiosAsync(ct);
        return CuentaDto.Desde(cuenta);
    }

    // OJO: leer el último número y sumar 1 alcanza para la prueba, pero dos aperturas a la vez sacarían el mismo número
    //      (el índice único de Numero haría fallar la segunda). En producción: una SEQUENCE de SQL Server.
    private async Task<string> SiguienteNumeroAsync(CancellationToken ct)
    {
        var ultimo = await repositorio.UltimoNumeroAsync(ct);
        return ultimo is null
            ? "1000000001"
            : (long.Parse(ultimo, CultureInfo.InvariantCulture) + 1).ToString(CultureInfo.InvariantCulture);
    }

    private DateTime Ahora() => reloj.GetUtcNow().UtcDateTime;

    private static NoEncontradoException NoExiste(int id) => new($"No existe la cuenta con id {id}.");
}
