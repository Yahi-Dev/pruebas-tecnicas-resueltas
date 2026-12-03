// PARA USAR ESTE ARCHIVO
// Qué hace: tests de [Authorize]: sin token 401, Usuario en endpoint de Admin 403, Admin 200/204,
//           token vencido o firmado con otra clave (u otro emisor/audiencia) 401, y clave corta que no deja arrancar.
// Dónde va: proyecto de tests.
// Depende de: ApiFactory (ayudantes de login), RelojFijo y TokenService (para fabricar tokens malos).

using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using AuthJwt.Api.Application;
using AuthJwt.Api.Configuracion;
using AuthJwt.Api.Domain;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace AuthJwt.Api.Tests;

public class AutorizacionTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    // El Admin semilla es el usuario 1; para fabricar tokens a mano basta con estos datos.
    private static readonly Usuario Admin = new() { Id = 1, Email = ApiFactory.AdminEmail, NombreCompleto = "Admin", Rol = Roles.Admin };

    private JwtOptions OpcionesDeLaApi => factory.Services.GetRequiredService<IOptions<JwtOptions>>().Value;

    [Fact]
    public async Task GetCuentas_SinToken_Devuelve401ConWwwAuthenticateBearer()
    {
        // Arrange
        var cliente = factory.CreateClient();

        // Act
        var respuesta = await cliente.GetAsync("api/cuentas");

        // Assert
        respuesta.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        respuesta.Headers.WwwAuthenticate.ToString().Should().StartWith("Bearer");
        respuesta.Content.Headers.ContentType!.MediaType.Should().Be("application/problem+json");
    }

    [Fact]
    public async Task GetCuentas_ConTokenDeUsuario_Devuelve200()
    {
        // Arrange
        var cliente = await factory.ClienteUsuarioNuevoAsync("cuentas@pruebas.local");

        // Act
        var respuesta = await cliente.GetAsync("api/cuentas");

        // Assert
        respuesta.StatusCode.Should().Be(HttpStatusCode.OK);
        (await respuesta.Content.ReadFromJsonAsync<JsonElement>()).GetArrayLength().Should().Be(3);
    }

    [Fact]
    public async Task EndpointsDeAdmin_ConTokenDeUsuario_Devuelven403()
    {
        // Arrange
        var cliente = await factory.ClienteUsuarioNuevoAsync("no.admin@pruebas.local");

        // Act
        var listar = await cliente.GetAsync("api/usuarios");                                            // policy SoloAdmin
        var cambiarRol = await cliente.PutAsJsonAsync("api/usuarios/1/rol", new { rol = Roles.Usuario });   // Roles = "Admin"

        // Assert
        listar.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        cambiarRol.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task GetUsuarios_ConTokenDeAdmin_Devuelve200SinElHash()
    {
        // Arrange
        var cliente = await factory.ClienteAdminAsync();

        // Act
        var respuesta = await cliente.GetAsync("api/usuarios");

        // Assert
        respuesta.StatusCode.Should().Be(HttpStatusCode.OK);
        var texto = await respuesta.Content.ReadAsStringAsync();
        texto.Should().Contain(ApiFactory.AdminEmail).And.NotContainEquivalentOf("passwordHash");
    }

    [Fact]
    public async Task CambiarRol_ConTokenDeAdmin_Devuelve204YElSiguienteLoginTraeElRolNuevo()
    {
        // Arrange
        const string email = "ascenso@pruebas.local";
        var registrado = await (await factory.RegistrarAsync(email)).Content.ReadFromJsonAsync<UsuarioDto>();
        var admin = await factory.ClienteAdminAsync();

        // Act
        var respuesta = await admin.PutAsJsonAsync($"api/usuarios/{registrado!.Id}/rol", new { rol = Roles.Admin });

        // Assert
        respuesta.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await factory.LoginAsync(email, ApiFactory.PasswordUsuario)).Rol.Should().Be(Roles.Admin);
    }

    [Fact]
    public async Task CambiarRol_UsuarioInexistente_Devuelve404()
    {
        // Arrange
        var admin = await factory.ClienteAdminAsync();

        // Act
        var respuesta = await admin.PutAsJsonAsync("api/usuarios/9999/rol", new { rol = Roles.Admin });

        // Assert
        respuesta.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task CambiarRol_RolQueNoExiste_Devuelve400()
    {
        // Arrange
        var admin = await factory.ClienteAdminAsync();

        // Act
        var respuesta = await admin.PutAsJsonAsync("api/usuarios/1/rol", new { rol = "SuperAdmin" });

        // Assert
        respuesta.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task GetCuentas_TokenVencido_Devuelve401()
    {
        // Arrange: token de Admin creado hace 2 horas que duraba 60 minutos (venció hace 1 hora).
        var tokens = new TokenService(Options.Create(OpcionesDeLaApi), new RelojFijo(DateTimeOffset.UtcNow.AddHours(-2)));
        var cliente = factory.ClienteConToken(tokens.Generar(Admin).Token);

        // Act
        var respuesta = await cliente.GetAsync("api/cuentas");

        // Assert
        respuesta.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        respuesta.Headers.WwwAuthenticate.ToString().Should().Contain("invalid_token").And.Contain("expired");
    }

    [Theory]
    [InlineData("otra-clave")]
    [InlineData("otro-emisor")]
    [InlineData("otra-audiencia")]
    public async Task GetCuentas_TokenQueNoEsDeEstaApi_Devuelve401(string variante)
    {
        // Arrange: el mismo usuario Admin, pero el token se firma o se emite con otros datos.
        var api = OpcionesDeLaApi;
        var otras = new JwtOptions
        {
            Emisor = variante == "otro-emisor" ? "OtroSistema" : api.Emisor,
            Audiencia = variante == "otra-audiencia" ? "OtraApi" : api.Audiencia,
            Clave = variante == "otra-clave" ? "una-clave-distinta-tambien-de-32-bytes-o-mas" : api.Clave,
            MinutosExpiracion = 60
        };
        var token = new TokenService(Options.Create(otras), TimeProvider.System).Generar(Admin).Token;

        // Act
        var respuesta = await factory.ClienteConToken(token).GetAsync("api/usuarios");

        // Assert
        respuesta.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        respuesta.Headers.WwwAuthenticate.ToString().Should().Contain("invalid_token");
    }

    [Fact]
    public async Task GetUsuarios_TokenDeUsuarioConElRolCambiadoAMano_Devuelve401()
    {
        // Arrange: el payload se puede leer y editar (no está cifrado), pero sin la clave no se puede volver a firmar.
        const string email = "tramposo@pruebas.local";
        (await factory.RegistrarAsync(email)).EnsureSuccessStatusCode();
        var partes = (await factory.LoginAsync(email, ApiFactory.PasswordUsuario)).Token.Split('.');
        var payload = Encoding.UTF8.GetString(Base64UrlEncoder.DecodeBytes(partes[1]));
        var payloadAlterado = Base64UrlEncoder.Encode(payload.Replace("\"role\":\"Usuario\"", "\"role\":\"Admin\""));

        // Act
        var respuesta = await factory.ClienteConToken($"{partes[0]}.{payloadAlterado}.{partes[2]}").GetAsync("api/usuarios");

        // Assert: 401 (firma inválida), ni siquiera llega a 403.
        payload.Should().Contain("\"role\":\"Usuario\"");
        respuesta.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public void Arranque_ClaveJwtDeMenosDe32Bytes_NoLevantaLaApi()
    {
        // Arrange
        using var api = new ApiConAjustes(new() { ["Jwt:Clave"] = "clave-corta" });

        // Act
        var arrancar = () => api.CreateClient();

        // Assert
        arrancar.Should().Throw<OptionsValidationException>().WithMessage("*al menos 32 bytes*");
    }
}
