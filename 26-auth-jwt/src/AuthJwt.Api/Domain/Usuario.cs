// PARA USAR ESTE ARCHIVO
// Qué hace: entidad Usuario (una fila de la tabla Usuarios). Guarda el HASH de la contraseña, nunca la contraseña.
// Dónde va: Domain/
// Depende de: Roles.cs.
// VA CONECTADO CON: Infrastructure/AppDbContext.cs (DbSet<Usuario>, índice único del Email).

namespace AuthJwt.Api.Domain;

public class Usuario
{
    public int Id { get; set; }

    // OJO: se guarda en minúsculas y sin espacios (UsuarioService.NormalizarEmail); el índice único lo protege.
    public string Email { get; set; } = string.Empty;

    public string NombreCompleto { get; set; } = string.Empty;

    // Formato de PasswordHasher: versión + algoritmo + iteraciones + sal + hash, todo en Base64.
    public string PasswordHash { get; set; } = string.Empty;

    // CAMBIA AQUÍ: si necesitas varios roles por usuario, pasa a una tabla UsuarioRoles.
    public string Rol { get; set; } = Roles.Usuario;

    public DateTime FechaCreacion { get; set; } = DateTime.UtcNow;
}
