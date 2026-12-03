// PARA USAR ESTE ARCHIVO
// Qué hace: endpoints solo para Admin, escritos de las dos formas:
//           GET api/usuarios con [Authorize(Policy = "SoloAdmin")] y PUT api/usuarios/{id}/rol con [Authorize(Roles = "Admin")].
//           Sin token: 401. Con token de Usuario: 403.
// Dónde va: Controllers/
// Depende de: IUsuarioService, Domain/Roles.cs y Politicas (Configuracion/AutenticacionJwtExtensions.cs).

using AuthJwt.Api.Application;
using AuthJwt.Api.Configuracion;
using AuthJwt.Api.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AuthJwt.Api.Controllers;

[ApiController]
[Route("api/usuarios")]
public class UsuariosController(IUsuarioService servicio) : ControllerBase
{
    // Forma 1: policy con nombre. La regla (RequireRole Admin) vive en AddAuthorization; aquí solo el nombre.
    // VA CONECTADO CON: AutenticacionJwtExtensions.AddAutenticacionJwt, PASO 4 (AddPolicy).
    [HttpGet]
    [Authorize(Policy = Politicas.SoloAdmin)]
    [ProducesResponseType<IReadOnlyList<UsuarioDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<IReadOnlyList<UsuarioDto>>> Listar(CancellationToken ct) =>
        Ok(await servicio.ListarAsync(ct));

    // Forma 2: rol directo en el atributo. Varios roles: [Authorize(Roles = "Admin,Supervisor")] (basta con uno).
    [HttpPut("{id:int}/rol")]
    [Authorize(Roles = Roles.Admin)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> CambiarRol(int id, CambiarRolDto dto, CancellationToken ct) =>
        await servicio.CambiarRolAsync(id, dto.Rol, ct)
            ? NoContent()
            : Problem(statusCode: StatusCodes.Status404NotFound, title: "Usuario no encontrado",
                detail: $"No existe un usuario con id {id}.");
}
