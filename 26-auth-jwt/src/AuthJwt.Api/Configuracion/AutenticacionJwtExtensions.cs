// PARA USAR ESTE ARCHIVO
// Qué hace: registra las Options "Jwt" validadas, la autenticación JwtBearer con TokenValidationParameters completo
//           y la autorización (roles + la policy "SoloAdmin").
// Dónde va: Configuracion/
// Depende de: JwtOptions.cs, Domain/Roles.cs y el paquete Microsoft.AspNetCore.Authentication.JwtBearer 8.0.34.
// Registrar: builder.Services.AddAutenticacionJwt(builder.Configuration); en Program.cs
//            y app.UseAuthentication(); app.UseAuthorization(); en ese orden, antes de MapControllers().

using System.Text;
using AuthJwt.Api.Domain;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace AuthJwt.Api.Configuracion;

// Nombres cortos de los claims. Con MapInboundClaims = false llegan tal cual a User.Claims.
public static class ClaimsJwt
{
    public const string Id = "sub";
    public const string Email = "email";
    public const string Nombre = "name";
    public const string Rol = "role";
    public const string IdToken = "jti";
}

// CAMBIA AQUÍ: una constante por cada policy con nombre que uses en [Authorize(Policy = ...)].
public static class Politicas
{
    public const string SoloAdmin = "SoloAdmin";
}

public static class AutenticacionJwtExtensions
{
    public static IServiceCollection AddAutenticacionJwt(this IServiceCollection services, IConfiguration configuracion)
    {
        // PASO 1: Options "Jwt" validadas al arrancar (clave de 32 bytes o más).
        services.AddOptions<JwtOptions>()
            .Bind(configuracion.GetSection(JwtOptions.Seccion))
            .ValidateDataAnnotations()
            .Validate(o => Encoding.UTF8.GetByteCount(o.Clave) >= JwtOptions.BytesMinimosClave,
                $"Jwt:Clave debe tener al menos {JwtOptions.BytesMinimosClave} bytes (256 bits) para HS256.")
            .ValidateOnStart();

        // PASO 2: JwtBearer como esquema por defecto: lee "Authorization: Bearer <token>" en cada petición.
        // SIN ESTO NO FUNCIONA: sin AddAuthentication().AddJwtBearer(), [Authorize] falla con
        // "No authenticationScheme was specified, and there was no DefaultChallengeScheme found".
        // OJO: el nombre del esquema por defecto es obligatorio si además hay cookies u otro esquema.
        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();

        // PASO 3: los parámetros de validación salen de las Options ya validadas (no del texto suelto de la config).
        services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<IOptions<JwtOptions>>((bearer, opciones) =>
            {
                var jwt = opciones.Value;

                // OJO: sin esto .NET renombra los claims ("role" pasa a http://schemas.microsoft.com/.../role
                //      y "sub" a .../nameidentifier) y User.FindFirst("role") devuelve null.
                bearer.MapInboundClaims = false;

                bearer.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = jwt.Emisor,
                    ValidateAudience = true,
                    ValidAudience = jwt.Audiencia,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = jwt.CrearClaveDeFirma(),
                    // Solo HS256: un token con otro "alg" (por ejemplo "none") se rechaza.
                    ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
                    // OJO: por defecto son 5 minutos de tolerancia; con eso un token vencido sigue sirviendo 5 minutos más.
                    ClockSkew = TimeSpan.FromSeconds(30),
                    // SIN ESTO NO FUNCIONA: [Authorize(Roles = "Admin")] busca el rol en este claim.
                    RoleClaimType = ClaimsJwt.Rol,
                    NameClaimType = ClaimsJwt.Nombre
                };
            });

        // PASO 4: autorización. Los roles se piden con [Authorize(Roles = Roles.Admin)];
        //         la policy con nombre agrupa la regla para pedirla con [Authorize(Policy = Politicas.SoloAdmin)].
        services.AddAuthorization(opciones =>
            opciones.AddPolicy(Politicas.SoloAdmin, politica => politica.RequireRole(Roles.Admin)));

        return services;
    }
}
