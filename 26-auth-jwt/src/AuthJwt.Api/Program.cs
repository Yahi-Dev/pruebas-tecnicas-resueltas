// PARA USAR ESTE ARCHIVO
// Qué hace: arranque de la API: registro y login con contraseñas hasheadas, JWT, [Authorize], roles y una policy.
//           Puerto 5260, Swagger con el botón Authorize en /swagger.
// Dónde va: src/AuthJwt.Api/Program.cs
// Depende de: Configuracion/AutenticacionJwtExtensions.cs, Configuracion/SwaggerConJwtExtensions.cs,
//             Infrastructure/BaseDeDatosExtensions.cs y los servicios de Application/.

using AuthJwt.Api.Application;
using AuthJwt.Api.Configuracion;
using AuthJwt.Api.Domain;
using AuthJwt.Api.Infrastructure;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.ModelBinding.Metadata;

var builder = WebApplication.CreateBuilder(args);

// PASO 1: base de datos (Sqlite por defecto o SqlServer con Database:Provider).
builder.Services.AddBaseDeDatos(builder.Configuration);

// PASO 2: hash de contraseñas (PBKDF2 con sal), generador de tokens y servicio de usuarios.
// SIN ESTO NO FUNCIONA: si falta el hasher, la API no arranca: "Unable to resolve service for type
// 'Microsoft.AspNetCore.Identity.IPasswordHasher`1[AuthJwt.Api.Domain.Usuario]' while attempting to activate '...UsuarioService'".
builder.Services.AddSingleton<IPasswordHasher<Usuario>, PasswordHasher<Usuario>>();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<ITokenService, TokenService>();
builder.Services.AddScoped<IUsuarioService, UsuarioService>();

// PASO 3: Options "Jwt" validadas, autenticación JwtBearer y autorización (roles + policy SoloAdmin).
builder.Services.AddAutenticacionJwt(builder.Configuration);

// PASO 4: controllers (errores de validación con nombres camelCase: "email", no "Email"),
//         ProblemDetails para todos los errores y Swagger con el botón Authorize.
builder.Services.AddControllers(opciones =>
    opciones.ModelMetadataDetailsProviders.Add(new SystemTextJsonValidationMetadataProvider()));
builder.Services.AddProblemDetails();
builder.Services.AddSwaggerConJwt();

var app = builder.Build();

// PASO 5: crea la BD y siembra el Admin de la configuración (AdminInicial en appsettings.Development.json).
await app.InicializarBaseDeDatosAsync();

// PASO 6: middlewares.
app.UseExceptionHandler();
app.UseStatusCodePages(); // el 401 y el 403 del JwtBearer salen sin cuerpo; así salen como ProblemDetails

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// OJO: el orden importa. UseAuthentication (lee el token y llena User) va ANTES de UseAuthorization
//      (revisa [Authorize]). Al revés, User llega vacío y todo responde 401 aunque el token sea bueno.
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();

// SIN ESTO NO FUNCIONA: WebApplicationFactory<Program> en los tests necesita que Program sea público
// (si falta: "'Program' is inaccessible due to its protection level").
public partial class Program { }
