// PARA USAR ESTE ARCHIVO
// Qué hace: genera el JWT firmado con HS256 con los claims del usuario (sub, email, name, role, jti) y su vencimiento.
// Dónde va: Application/
// Depende de: Configuracion/JwtOptions.cs, Configuracion/AutenticacionJwtExtensions.cs (ClaimsJwt) y TimeProvider.
// Registrar: builder.Services.AddSingleton(TimeProvider.System);
//            builder.Services.AddSingleton<ITokenService, TokenService>(); en Program.cs

using System.Security.Claims;
using AuthJwt.Api.Configuracion;
using AuthJwt.Api.Domain;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace AuthJwt.Api.Application;

public sealed record TokenGenerado(string Token, DateTime ExpiraEn);

public interface ITokenService
{
    TokenGenerado Generar(Usuario usuario);
}

// TimeProvider (de .NET 8) da la hora actual; en los tests se cambia por un reloj fijo para probar el vencimiento.
public sealed class TokenService(IOptions<JwtOptions> opciones, TimeProvider reloj) : ITokenService
{
    public TokenGenerado Generar(Usuario usuario)
    {
        var jwt = opciones.Value;
        var ahora = reloj.GetUtcNow().UtcDateTime;
        var expira = ahora.AddMinutes(jwt.MinutosExpiracion);

        // PASO 1: los claims. OJO: el payload NO va cifrado (es Base64); nada de contraseñas ni datos sensibles.
        // CAMBIA AQUÍ: agrega claims propios (ej. "sucursal") si los vas a usar en policies.
        var claims = new List<Claim>
        {
            new(ClaimsJwt.Id, usuario.Id.ToString()),
            new(ClaimsJwt.Email, usuario.Email),
            new(ClaimsJwt.Nombre, usuario.NombreCompleto),
            new(ClaimsJwt.Rol, usuario.Rol),
            new(ClaimsJwt.IdToken, Guid.NewGuid().ToString()) // id único del token (sirve para revocarlo)
        };

        // PASO 2: firma con la clave simétrica de la configuración.
        // VA CONECTADO CON: AutenticacionJwtExtensions (IssuerSigningKey usa la misma clave para validar).
        var credenciales = new SigningCredentials(jwt.CrearClaveDeFirma(), SecurityAlgorithms.HmacSha256);

        // PASO 3: arma y serializa el token (header.payload.firma).
        // Forma clásica equivalente (System.IdentityModel.Tokens.Jwt):
        //   new JwtSecurityTokenHandler().WriteToken(new JwtSecurityToken(jwt.Emisor, jwt.Audiencia, claims, ahora, expira, credenciales));
        var token = new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = jwt.Emisor,
            Audience = jwt.Audiencia,
            Subject = new ClaimsIdentity(claims),
            IssuedAt = ahora,
            NotBefore = ahora,
            Expires = expira,
            SigningCredentials = credenciales
        });

        return new TokenGenerado(token, expira);
    }
}
