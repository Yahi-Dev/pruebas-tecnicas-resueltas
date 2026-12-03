// PARA USAR ESTE ARCHIVO
// Qué hace: POST api/auth/registro (201/400/409), POST api/auth/login (200 con token / 401) y GET api/auth/yo
//           (los claims del token). La clase pide token y registro/login lo liberan con [AllowAnonymous].
// Dónde va: Controllers/
// Depende de: IUsuarioService y los DTOs de Application/UsuarioDtos.cs.
// VA CONECTADO CON: Configuracion/AutenticacionJwtExtensions.cs (ClaimsJwt: nombres de los claims que lee "yo").

using AuthJwt.Api.Application;
using AuthJwt.Api.Configuracion;
using AuthJwt.Api.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AuthJwt.Api.Controllers;

[ApiController]
[Route("api/auth")]
[Authorize]
public class AuthController(IUsuarioService servicio) : ControllerBase
{
    [HttpPost("registro")]
    [AllowAnonymous]
    [ProducesResponseType<UsuarioDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Registrar(RegistroDto dto, CancellationToken ct)
    {
        var usuario = await servicio.RegistrarAsync(dto, ct);
        if (usuario is null)
            return Problem(statusCode: StatusCodes.Status409Conflict, title: "Email ya registrado",
                detail: "Ya existe un usuario con ese email.");

        // 201 sin Location: no hay un GET público del usuario. El token se pide después con el login.
        return StatusCode(StatusCodes.Status201Created, usuario);
    }

    [HttpPost("login")]
    [AllowAnonymous]
    [ProducesResponseType<LoginRespuesta>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Login(LoginDto dto, CancellationToken ct)
    {
        var respuesta = await servicio.LoginAsync(dto, ct);

        // OJO: el mismo mensaje para "no existe" y "contraseña mala"; si los distingues, regalas la lista de emails.
        return respuesta is null
            ? Problem(statusCode: StatusCodes.Status401Unauthorized, title: "Credenciales inválidas",
                detail: "Email o contraseña incorrectos.")
            : Ok(respuesta);
    }

    // Cualquier usuario con token válido. User sale del token, sin ir a la base de datos.
    [HttpGet("yo")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public IActionResult Yo() => Ok(new
    {
        id = User.FindFirst(ClaimsJwt.Id)?.Value,
        email = User.FindFirst(ClaimsJwt.Email)?.Value,
        nombre = User.Identity?.Name,               // sale del claim "name" (NameClaimType)
        rol = User.FindFirst(ClaimsJwt.Rol)?.Value,
        esAdmin = User.IsInRole(Roles.Admin),       // usa el claim "role" (RoleClaimType)
        claims = User.Claims.Select(c => new { tipo = c.Type, valor = c.Value })
    });
}
