// PARA USAR ESTE ARCHIVO
// Qué hace: Options de la sección "Jwt" de appsettings.json (emisor, audiencia, clave y minutos de vida del token).
// Dónde va: Configuracion/
// Depende de: appsettings.json (Emisor, Audiencia, MinutosExpiracion) y appsettings.Development.json (Clave).
// Registrar: builder.Services.AddAutenticacionJwt(builder.Configuration); (AutenticacionJwtExtensions.cs)
// OJO: la validación corre al arrancar (ValidateOnStart). Si falta la clave o es corta, la API NO levanta.

using System.ComponentModel.DataAnnotations;
using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace AuthJwt.Api.Configuracion;

public sealed class JwtOptions
{
    public const string Seccion = "Jwt";

    // HS256 pide una clave de 256 bits como mínimo (32 bytes).
    public const int BytesMinimosClave = 32;

    // Quién firma el token (claim "iss"). La API rechaza tokens de otro emisor.
    [Required(ErrorMessage = "Falta Jwt:Emisor.")]
    public string Emisor { get; set; } = string.Empty;

    // Para quién es el token (claim "aud"). Evita que un token de otra API sirva aquí.
    [Required(ErrorMessage = "Falta Jwt:Audiencia.")]
    public string Audiencia { get; set; } = string.Empty;

    // OJO: secreta. En desarrollo va en appsettings.Development.json; en producción en la variable de entorno
    //      Jwt__Clave o en user-secrets / Key Vault. Nunca en appsettings.json ni en el código.
    [Required(ErrorMessage = "Falta Jwt:Clave (en producción: variable de entorno Jwt__Clave).")]
    public string Clave { get; set; } = string.Empty;

    [Range(1, 1440, ErrorMessage = "Jwt:MinutosExpiracion debe estar entre 1 y 1440.")]
    public int MinutosExpiracion { get; set; } = 60;

    // La misma clave firma (TokenService) y valida (AutenticacionJwtExtensions).
    public SymmetricSecurityKey CrearClaveDeFirma() => new(Encoding.UTF8.GetBytes(Clave));
}
