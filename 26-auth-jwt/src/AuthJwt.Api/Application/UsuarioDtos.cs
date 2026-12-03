// PARA USAR ESTE ARCHIVO
// Qué hace: DTOs de registro, login, respuesta con el token, usuario y cambio de rol, con sus validaciones.
// Dónde va: Application/
// Depende de: Domain/Usuario.cs y Domain/Roles.cs.
// OJO: con [ApiController], si una validación falla la API responde 400 ValidationProblemDetails sola.

using System.ComponentModel.DataAnnotations;
using AuthJwt.Api.Domain;

namespace AuthJwt.Api.Application;

// Body de POST api/auth/registro: { email, nombreCompleto, password }.
// OJO: NO tiene Rol a propósito. Si el JSON trae "rol": "Admin" se ignora; nadie se registra solo como Admin.
public sealed class RegistroDto
{
    [Required(ErrorMessage = "El email es obligatorio.")]
    [EmailAddress(ErrorMessage = "El email no tiene un formato válido.")]
    [StringLength(150, ErrorMessage = "El email no puede pasar de 150 caracteres.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "El nombre completo es obligatorio.")]
    [StringLength(100, MinimumLength = 3, ErrorMessage = "El nombre debe tener entre 3 y 100 caracteres.")]
    public string NombreCompleto { get; set; } = string.Empty;

    // CAMBIA AQUÍ: la política de contraseñas que pida el enunciado.
    [Required(ErrorMessage = "La contraseña es obligatoria.")]
    [StringLength(100, MinimumLength = 8, ErrorMessage = "La contraseña debe tener entre 8 y 100 caracteres.")]
    [RegularExpression("^(?=.*[A-Za-z])(?=.*[0-9]).*$", ErrorMessage = "La contraseña debe tener al menos una letra y un número.")]
    public string Password { get; set; } = string.Empty;
}

// Body de POST api/auth/login: { email, password }. Aquí no se valida el formato: si no coincide, 401.
public sealed class LoginDto
{
    [Required(ErrorMessage = "El email es obligatorio.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "La contraseña es obligatoria.")]
    public string Password { get; set; } = string.Empty;
}

// Respuesta del login. JSON: { token, expiraEn, email, rol }.
public sealed record LoginRespuesta(string Token, DateTime ExpiraEn, string Email, string Rol);

// Lo que se muestra de un usuario. OJO: nunca devuelvas el PasswordHash.
public sealed record UsuarioDto(int Id, string Email, string NombreCompleto, string Rol, DateTime FechaCreacion)
{
    public static UsuarioDto Desde(Usuario usuario) =>
        new(usuario.Id, usuario.Email, usuario.NombreCompleto, usuario.Rol, usuario.FechaCreacion);
}

// Body de PUT api/usuarios/{id}/rol: { rol: "Admin" | "Usuario" }.
public sealed class CambiarRolDto
{
    [Required(ErrorMessage = "El rol es obligatorio.")]
    [AllowedValues(Roles.Admin, Roles.Usuario, ErrorMessage = "El rol debe ser Admin o Usuario.")]
    public string Rol { get; set; } = string.Empty;
}
