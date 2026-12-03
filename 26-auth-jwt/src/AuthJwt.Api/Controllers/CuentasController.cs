// PARA USAR ESTE ARCHIVO
// Qué hace: recurso de ejemplo protegido. GET api/cuentas pide token válido de cualquier rol (sin token: 401).
// Dónde va: Controllers/
// Depende de: la autenticación de Configuracion/AutenticacionJwtExtensions.cs.
// CAMBIA AQUÍ: en tu API, pon [Authorize] en tus controllers existentes; los datos de abajo son de ejemplo.

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AuthJwt.Api.Controllers;

public sealed record CuentaEjemploDto(int Id, string NumeroCuenta, string Tipo, decimal Saldo);

[ApiController]
[Route("api/cuentas")]
[Authorize] // cualquier usuario autenticado, sin importar el rol
public class CuentasController : ControllerBase
{
    private static readonly CuentaEjemploDto[] Cuentas =
    [
        new(1, "1000000001", "Ahorro", 25_000m),
        new(2, "1000000002", "Corriente", 8_500.50m),
        new(3, "1000000003", "Ahorro", 120_000m)
    ];

    [HttpGet]
    [ProducesResponseType<IEnumerable<CuentaEjemploDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public ActionResult<IEnumerable<CuentaEjemploDto>> Listar() => Ok(Cuentas);
}
