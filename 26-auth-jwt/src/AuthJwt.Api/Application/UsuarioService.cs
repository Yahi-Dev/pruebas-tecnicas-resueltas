// PARA USAR ESTE ARCHIVO
// Qué hace: registro (siempre rol Usuario, email sin repetir), login (verifica el hash y devuelve el JWT),
//           listado de usuarios y cambio de rol.
// Dónde va: Application/
// Depende de: AppDbContext, IPasswordHasher<Usuario> (Microsoft.Extensions.Identity.Core 8.0.34) e ITokenService.
// Registrar: builder.Services.AddSingleton<IPasswordHasher<Usuario>, PasswordHasher<Usuario>>();
//            builder.Services.AddScoped<IUsuarioService, UsuarioService>(); en Program.cs

using AuthJwt.Api.Domain;
using AuthJwt.Api.Infrastructure;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace AuthJwt.Api.Application;

public interface IUsuarioService
{
    // null = el email ya está registrado (409).
    Task<UsuarioDto?> RegistrarAsync(RegistroDto dto, CancellationToken ct = default);

    // null = email inexistente o contraseña mala (401, mismo mensaje en los dos casos).
    Task<LoginRespuesta?> LoginAsync(LoginDto dto, CancellationToken ct = default);

    Task<IReadOnlyList<UsuarioDto>> ListarAsync(CancellationToken ct = default);

    // false = el usuario no existe (404).
    Task<bool> CambiarRolAsync(int id, string rol, CancellationToken ct = default);
}

public sealed class UsuarioService(
    AppDbContext db,
    IPasswordHasher<Usuario> hasher,
    ITokenService tokens,
    ILogger<UsuarioService> logger) : IUsuarioService
{
    // OJO: SQLite compara textos distinguiendo mayúsculas; sin normalizar, "Ana@x.com" y "ana@x.com" serían dos usuarios.
    public static string NormalizarEmail(string email) => email.Trim().ToLowerInvariant();

    public async Task<UsuarioDto?> RegistrarAsync(RegistroDto dto, CancellationToken ct = default)
    {
        // PASO 1: email único (409). El índice único de AppDbContext frena dos registros simultáneos.
        // OJO: el 409 confirma que ese email existe; si piden no revelarlo, se responde igual que un registro
        //      exitoso y se avisa por correo al dueño de la cuenta.
        var email = NormalizarEmail(dto.Email);
        if (await db.Usuarios.AnyAsync(u => u.Email == email, ct))
            return null;

        // PASO 2: el rol lo pone el servidor, nunca el cliente.
        var usuario = new Usuario { Email = email, NombreCompleto = dto.NombreCompleto.Trim(), Rol = Roles.Usuario };

        // PASO 3: se guarda el hash (PBKDF2 con sal aleatoria), no la contraseña.
        usuario.PasswordHash = hasher.HashPassword(usuario, dto.Password);

        db.Usuarios.Add(usuario);
        await db.SaveChangesAsync(ct);

        // OJO: nunca escribas la contraseña ni el token en el log.
        logger.LogInformation("Usuario {UsuarioId} registrado", usuario.Id);
        return UsuarioDto.Desde(usuario);
    }

    public async Task<LoginRespuesta?> LoginAsync(LoginDto dto, CancellationToken ct = default)
    {
        // PASO 1: buscar por email. Si no existe, la respuesta es la MISMA que con contraseña mala
        //         para no confirmarle a un atacante qué emails están registrados.
        var email = NormalizarEmail(dto.Email);
        var usuario = await db.Usuarios.FirstOrDefaultAsync(u => u.Email == email, ct);
        if (usuario is null)
            return null;

        // PASO 2: comparar contra el hash. PasswordHasher saca la sal y las iteraciones del propio hash.
        var resultado = hasher.VerifyHashedPassword(usuario, usuario.PasswordHash, dto.Password);
        if (resultado == PasswordVerificationResult.Failed)
        {
            logger.LogWarning("Login fallido del usuario {UsuarioId}", usuario.Id);
            return null;
        }

        // PASO 3: la contraseña es correcta pero el hash es de un formato viejo (menos iteraciones u otro algoritmo):
        //         se vuelve a calcular con el formato actual. Es el único momento en que tenemos la contraseña.
        if (resultado == PasswordVerificationResult.SuccessRehashNeeded)
        {
            usuario.PasswordHash = hasher.HashPassword(usuario, dto.Password);
            await db.SaveChangesAsync(ct);
            logger.LogInformation("Hash del usuario {UsuarioId} actualizado al formato actual", usuario.Id);
        }

        // PASO 4: generar el JWT.
        var token = tokens.Generar(usuario);
        return new LoginRespuesta(token.Token, token.ExpiraEn, usuario.Email, usuario.Rol);
    }

    public async Task<IReadOnlyList<UsuarioDto>> ListarAsync(CancellationToken ct = default) =>
        await db.Usuarios.AsNoTracking()
            .OrderBy(u => u.Id)
            .Select(u => new UsuarioDto(u.Id, u.Email, u.NombreCompleto, u.Rol, u.FechaCreacion))
            .ToListAsync(ct);

    public async Task<bool> CambiarRolAsync(int id, string rol, CancellationToken ct = default)
    {
        var usuario = await db.Usuarios.FirstOrDefaultAsync(u => u.Id == id, ct);
        if (usuario is null)
            return false;

        // OJO: el token que el usuario ya tiene sigue diciendo el rol viejo hasta que vence o vuelve a hacer login.
        usuario.Rol = rol;
        await db.SaveChangesAsync(ct);
        logger.LogInformation("Usuario {UsuarioId} ahora tiene el rol {Rol}", id, rol);
        return true;
    }
}
