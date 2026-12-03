// PARA USAR ESTE ARCHIVO
// Qué hace: tests de registro y login por HTTP: token, 409, 400, 401 con el mismo mensaje, rol forzado a Usuario,
//           hash en la base (no la contraseña), rehash de formatos viejos y GET api/auth/yo.
// Dónde va: proyecto de tests.
// Depende de: ApiFactory. Cada test usa su propio email para no depender del orden en que corren.

using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AuthJwt.Api.Application;
using AuthJwt.Api.Domain;
using AuthJwt.Api.Infrastructure;
using FluentAssertions;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace AuthJwt.Api.Tests;

public class AuthTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private readonly HttpClient _cliente = factory.CreateClient();

    [Fact]
    public async Task RegistroYLogin_DatosValidos_DevuelvenUnTokenConRolUsuario()
    {
        // Arrange
        const string email = "registro.login@pruebas.local";

        // Act
        var registro = await factory.RegistrarAsync(email);
        var login = await _cliente.PostAsJsonAsync("api/auth/login", new { email, password = ApiFactory.PasswordUsuario });

        // Assert
        registro.StatusCode.Should().Be(HttpStatusCode.Created);
        login.StatusCode.Should().Be(HttpStatusCode.OK);
        var cuerpo = await login.Content.ReadFromJsonAsync<LoginRespuesta>();
        cuerpo!.Token.Split('.').Should().HaveCount(3, "un JWT es header.payload.firma");
        cuerpo.Email.Should().Be(email);
        cuerpo.Rol.Should().Be(Roles.Usuario);
        cuerpo.ExpiraEn.Should().BeCloseTo(DateTime.UtcNow.AddMinutes(60), TimeSpan.FromMinutes(1));
    }

    [Fact]
    public async Task Registro_ConRolAdminEnElJson_CreaElUsuarioConRolUsuario()
    {
        // Arrange: un cliente "listo" intenta registrarse como Admin.
        var cuerpo = new { email = "quiere.ser.admin@pruebas.local", nombreCompleto = "Usuario Listo", password = "Clave12345", rol = "Admin" };

        // Act
        var respuesta = await _cliente.PostAsJsonAsync("api/auth/registro", cuerpo);

        // Assert
        respuesta.StatusCode.Should().Be(HttpStatusCode.Created);
        (await respuesta.Content.ReadFromJsonAsync<UsuarioDto>())!.Rol.Should().Be(Roles.Usuario);
    }

    [Fact]
    public async Task Registro_EmailRepetidoConOtrasMayusculas_Devuelve409()
    {
        // Arrange
        (await factory.RegistrarAsync("repetido@pruebas.local")).EnsureSuccessStatusCode();

        // Act
        var respuesta = await factory.RegistrarAsync("  REPETIDO@pruebas.local ");

        // Assert
        respuesta.StatusCode.Should().Be(HttpStatusCode.Conflict);
        respuesta.Content.Headers.ContentType!.MediaType.Should().Be("application/problem+json");
    }

    [Fact]
    public async Task Registro_DatosInvalidos_Devuelve400ConCadaCampoQueFalla()
    {
        // Arrange: email sin formato, nombre vacío y contraseña corta.
        var cuerpo = new { email = "no-es-email", nombreCompleto = "", password = "corta" };

        // Act
        var respuesta = await _cliente.PostAsJsonAsync("api/auth/registro", cuerpo);

        // Assert
        respuesta.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var problema = await respuesta.Content.ReadFromJsonAsync<JsonElement>();
        problema.GetProperty("errors").EnumerateObject().Select(e => e.Name)
            .Should().BeEquivalentTo("email", "nombreCompleto", "password");
    }

    [Theory]
    [InlineData("1234567890")]   // sin letras
    [InlineData("SoloLetras")]   // sin números
    public async Task Registro_ContrasenaSinLetrasONumeros_Devuelve400(string password)
    {
        // Arrange
        var cuerpo = new { email = $"clave.{password}@pruebas.local", nombreCompleto = "Usuario de Prueba", password };

        // Act
        var respuesta = await _cliente.PostAsJsonAsync("api/auth/registro", cuerpo);

        // Assert
        respuesta.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Login_EmailInexistenteYContrasenaMala_Devuelven401ConElMismoMensaje()
    {
        // Arrange
        const string email = "login.malo@pruebas.local";
        (await factory.RegistrarAsync(email)).EnsureSuccessStatusCode();

        // Act
        var contrasenaMala = await _cliente.PostAsJsonAsync("api/auth/login", new { email, password = "Equivocada99" });
        var emailInexistente = await _cliente.PostAsJsonAsync("api/auth/login", new { email = "nadie@pruebas.local", password = "Equivocada99" });

        // Assert
        contrasenaMala.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        emailInexistente.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        var detalle1 = (await contrasenaMala.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("detail").GetString();
        var detalle2 = (await emailInexistente.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("detail").GetString();
        detalle1.Should().Be("Email o contraseña incorrectos.").And.Be(detalle2);
    }

    [Fact]
    public async Task Registro_EnLaBase_GuardaElHashYNoLaContrasena()
    {
        // Arrange
        const string email = "hash@pruebas.local";

        // Act
        (await factory.RegistrarAsync(email)).EnsureSuccessStatusCode();

        // Assert: se lee la fila directo de la base.
        using var scope = factory.Services.CreateScope();
        var usuario = await scope.ServiceProvider.GetRequiredService<AppDbContext>().Usuarios.SingleAsync(u => u.Email == email);
        usuario.PasswordHash.Should().NotBe(ApiFactory.PasswordUsuario).And.NotContain(ApiFactory.PasswordUsuario);
        usuario.PasswordHash.Should().StartWith("AQAAAA", "es el formato V3 de PasswordHasher (PBKDF2) en Base64");

        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<Usuario>>();
        hasher.VerifyHashedPassword(usuario, usuario.PasswordHash, ApiFactory.PasswordUsuario)
            .Should().Be(PasswordVerificationResult.Success);
    }

    [Fact]
    public async Task Registro_MismaContrasenaDosUsuarios_GuardaHashesDistintosPorLaSal()
    {
        // Arrange + Act
        (await factory.RegistrarAsync("sal.uno@pruebas.local")).EnsureSuccessStatusCode();
        (await factory.RegistrarAsync("sal.dos@pruebas.local")).EnsureSuccessStatusCode();

        // Assert
        using var scope = factory.Services.CreateScope();
        var hashes = await scope.ServiceProvider.GetRequiredService<AppDbContext>().Usuarios
            .Where(u => u.Email.StartsWith("sal.")).Select(u => u.PasswordHash).ToListAsync();
        hashes.Should().HaveCount(2).And.OnlyHaveUniqueItems();
    }

    [Fact]
    public async Task Login_HashConMenosIteraciones_EntraYActualizaElHash()
    {
        // Arrange: un usuario "migrado" con un hash de 10,000 iteraciones (el actual usa 100,000).
        const string email = "hash.viejo@pruebas.local";
        var hasherViejo = new PasswordHasher<Usuario>(Options.Create(new PasswordHasherOptions { IterationCount = 10_000 }));
        var usuario = new Usuario { Email = email, NombreCompleto = "Usuario Migrado", Rol = Roles.Usuario };
        usuario.PasswordHash = hasherViejo.HashPassword(usuario, ApiFactory.PasswordUsuario);
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            db.Usuarios.Add(usuario);
            await db.SaveChangesAsync();
        }
        var hashAntes = usuario.PasswordHash;

        // Act
        var login = await _cliente.PostAsJsonAsync("api/auth/login", new { email, password = ApiFactory.PasswordUsuario });

        // Assert: entra, y el hash guardado ya no pide rehash.
        login.StatusCode.Should().Be(HttpStatusCode.OK);
        using var scope2 = factory.Services.CreateScope();
        var guardado = await scope2.ServiceProvider.GetRequiredService<AppDbContext>().Usuarios.AsNoTracking().SingleAsync(u => u.Email == email);
        guardado.PasswordHash.Should().NotBe(hashAntes);
        scope2.ServiceProvider.GetRequiredService<IPasswordHasher<Usuario>>()
            .VerifyHashedPassword(guardado, guardado.PasswordHash, ApiFactory.PasswordUsuario)
            .Should().Be(PasswordVerificationResult.Success);
    }

    [Fact]
    public async Task Yo_ConToken_DevuelveLosClaimsDelUsuario()
    {
        // Arrange
        var cliente = await factory.ClienteUsuarioNuevoAsync("yo@pruebas.local");

        // Act
        var yo = await cliente.GetFromJsonAsync<JsonElement>("api/auth/yo");

        // Assert
        yo.GetProperty("email").GetString().Should().Be("yo@pruebas.local");
        yo.GetProperty("rol").GetString().Should().Be(Roles.Usuario);
        yo.GetProperty("nombre").GetString().Should().Be("Usuario de Prueba");
        yo.GetProperty("esAdmin").GetBoolean().Should().BeFalse();
        yo.GetProperty("claims").EnumerateArray().Select(c => c.GetProperty("tipo").GetString())
            .Should().Contain(["sub", "email", "name", "role", "jti", "iss", "aud", "exp"]);
    }
}
