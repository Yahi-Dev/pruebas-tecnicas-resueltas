// PARA USAR ESTE ARCHIVO
// Qué hace: tests unitarios del generador de tokens (sin levantar la API): claims, emisor, audiencia,
//           algoritmo, vencimiento exacto con un reloj fijo, payload legible sin la clave y validación de la firma.
// Dónde va: proyecto de tests.
// Depende de: TokenService, JwtOptions y RelojFijo (ApiFactory.cs).

using System.Text;
using AuthJwt.Api.Application;
using AuthJwt.Api.Configuracion;
using AuthJwt.Api.Domain;
using FluentAssertions;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace AuthJwt.Api.Tests;

public class TokenServiceTests
{
    private static readonly DateTimeOffset Ahora = new(2026, 12, 3, 14, 0, 0, TimeSpan.Zero);

    private static readonly JwtOptions Opciones = new()
    {
        Emisor = "AuthJwt.Api",
        Audiencia = "AuthJwt.Clientes",
        Clave = "clave-de-los-tests-unitarios-de-32-bytes-o-mas",
        MinutosExpiracion = 45
    };

    private static readonly Usuario Ana = new() { Id = 7, Email = "ana@pruebas.local", NombreCompleto = "Ana Pérez", Rol = Roles.Usuario };

    private static TokenService CrearServicio(JwtOptions? opciones = null) =>
        new(Options.Create(opciones ?? Opciones), new RelojFijo(Ahora));

    [Fact]
    public void Generar_Usuario_IncluyeSusClaimsEmisorAudienciaYAlgoritmo()
    {
        // Arrange
        var servicio = CrearServicio();

        // Act
        var jwt = new JsonWebToken(servicio.Generar(Ana).Token);

        // Assert
        jwt.Alg.Should().Be(SecurityAlgorithms.HmacSha256);
        jwt.Issuer.Should().Be("AuthJwt.Api");
        jwt.Audiences.Should().Equal("AuthJwt.Clientes");
        jwt.GetClaim(ClaimsJwt.Id).Value.Should().Be("7");
        jwt.GetClaim(ClaimsJwt.Email).Value.Should().Be("ana@pruebas.local");
        jwt.GetClaim(ClaimsJwt.Nombre).Value.Should().Be("Ana Pérez");
        jwt.GetClaim(ClaimsJwt.Rol).Value.Should().Be(Roles.Usuario);
        Guid.TryParse(jwt.GetClaim(ClaimsJwt.IdToken).Value, out _).Should().BeTrue();
    }

    [Fact]
    public void Generar_RelojFijo_VenceJustoEnLosMinutosConfigurados()
    {
        // Arrange
        var servicio = CrearServicio();

        // Act
        var generado = servicio.Generar(Ana);
        var jwt = new JsonWebToken(generado.Token);

        // Assert: exp = ahora + 45 minutos; iat y nbf = ahora.
        var esperado = Ahora.UtcDateTime.AddMinutes(45);
        generado.ExpiraEn.Should().Be(esperado);
        jwt.ValidTo.Should().Be(esperado);
        jwt.ValidFrom.Should().Be(Ahora.UtcDateTime);
        jwt.IssuedAt.Should().Be(Ahora.UtcDateTime);
    }

    [Fact]
    public void Generar_DosVeces_CadaTokenTieneSuPropioJti()
    {
        // Arrange
        var servicio = CrearServicio();

        // Act
        var jti1 = new JsonWebToken(servicio.Generar(Ana).Token).Id;
        var jti2 = new JsonWebToken(servicio.Generar(Ana).Token).Id;

        // Assert
        jti1.Should().NotBe(jti2);
    }

    [Fact]
    public void Generar_PayloadSinCifrar_SeLeeConBase64SinLaClave()
    {
        // Arrange
        var token = CrearServicio().Generar(Ana).Token;

        // Act: cualquiera que vea el token puede leer el payload (por eso no lleva datos sensibles).
        var payload = Encoding.UTF8.GetString(Base64UrlEncoder.DecodeBytes(token.Split('.')[1]));

        // Assert
        payload.Should().Contain("\"email\":\"ana@pruebas.local\"").And.Contain("\"role\":\"Usuario\"");
    }

    [Fact]
    public async Task Generar_ValidadoConLaMismaClave_EsValidoYConOtraClaveNo()
    {
        // Arrange: el reloj fijo es una fecha concreta; no se revisa la vida del token para no depender del día en que corre.
        var token = CrearServicio().Generar(Ana).Token;
        TokenValidationParameters Parametros(string clave) => new()
        {
            ValidIssuer = Opciones.Emisor,
            ValidAudience = Opciones.Audiencia,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(clave)),
            ValidateLifetime = false
        };
        var handler = new JsonWebTokenHandler();

        // Act
        var conLaMisma = await handler.ValidateTokenAsync(token, Parametros(Opciones.Clave));
        var conOtra = await handler.ValidateTokenAsync(token, Parametros("otra-clave-distinta-tambien-de-32-bytes-o-mas"));

        // Assert
        conLaMisma.IsValid.Should().BeTrue();
        conOtra.IsValid.Should().BeFalse();
        conOtra.Exception.Should().BeAssignableTo<SecurityTokenInvalidSignatureException>();
    }
}
