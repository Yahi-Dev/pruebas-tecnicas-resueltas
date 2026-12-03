# 26 - Autenticación con JWT y roles (Admin / Usuario)

## Enunciado
> Agrega seguridad a una API bancaria:
> - Registro (`POST api/auth/registro`) y login (`POST api/auth/login`) de usuarios con email único.
> - Las contraseñas nunca se guardan en texto plano: solo un hash con sal.
> - El login devuelve un JWT con su fecha de vencimiento; las credenciales malas responden 401 sin decir si falló el email o la contraseña.
> - Los endpoints se protegen con `[Authorize]`; hay dos roles, Admin y Usuario, y algunas operaciones son solo para Admin (403 para los demás).
> - El primer Admin se crea al arrancar con datos de configuración, nunca escritos en el código.
> - Swagger debe permitir probar con el token. Incluye tests de integración y unitarios.

API en `http://localhost:5260` (Swagger en `/swagger`, botón **Authorize**). Con `dotnet run` usa SQLite (`auth.db`); con `--Database:Provider=SqlServer`, LocalDB. Admin de desarrollo: `admin@banco.local` / `Admin12345` (sale de [appsettings.Development.json](src/AuthJwt.Api/appsettings.Development.json)).

| Endpoint | Quién entra | Respuestas |
|---|---|---|
| `POST api/auth/registro` | cualquiera (`[AllowAnonymous]`) | 201 con el usuario (rol siempre Usuario), 400 por campo, 409 email repetido |
| `POST api/auth/login` | cualquiera (`[AllowAnonymous]`) | 200 `{ token, expiraEn, email, rol }`, 401 "Email o contraseña incorrectos." |
| `GET api/auth/yo` | con token | 200 con los claims del token, 401 |
| `GET api/cuentas` | con token, cualquier rol (`[Authorize]`) | 200, 401 |
| `GET api/usuarios` | `[Authorize(Policy = "SoloAdmin")]` | 200, 401, 403 |
| `PUT api/usuarios/{id}/rol` | `[Authorize(Roles = "Admin")]` | 204, 400, 401, 403, 404 |

## Copiar y pegar en 7 pasos
1. En tu API: `dotnet add package Microsoft.AspNetCore.Authentication.JwtBearer --version 8.0.34` y `dotnet add package Microsoft.Extensions.Identity.Core --version 8.0.34` (trae `PasswordHasher`).
2. Copia `Domain/Usuario.cs` y `Domain/Roles.cs`. En tu `AppDbContext` agrega `public DbSet<Usuario> Usuarios => Set<Usuario>();` y el bloque `modelBuilder.Entity<Usuario>(...)` de [AppDbContext.cs](src/AuthJwt.Api/Infrastructure/AppDbContext.cs) (email único).
3. Copia la carpeta `Configuracion/` completa (Options `Jwt`, JwtBearer, policy `SoloAdmin` y Swagger con Authorize).
4. Copia `Application/` (DTOs, `TokenService`, `UsuarioService`) y `Controllers/AuthController.cs`; `UsuariosController.cs` solo si piden administrar roles.
5. En `Program.cs` copia los registros del PASO 2 al 4 (hasher, `TimeProvider`, `TokenService`, `UsuarioService`, `AddAutenticacionJwt`, `AddSwaggerConJwt`) y pon `app.UseAuthentication(); app.UseAuthorization();` en ese orden, antes de `MapControllers()`.
6. En `appsettings.json` agrega la sección `Jwt` (Emisor, Audiencia, MinutosExpiracion); en `appsettings.Development.json`, `Jwt:Clave` (32 bytes o más) y `AdminInicial`. Copia el PASO 2 de `InicializarBaseDeDatosAsync` para sembrar el Admin.
7. Pon `[Authorize]` en tus controllers (`[Authorize(Roles = Roles.Admin)]` o `[Authorize(Policy = Politicas.SoloAdmin)]` donde haga falta), crea la tabla (`EnsureCreated` o `dotnet ef migrations add Usuarios`) y recorre el flujo con [AuthJwt.Api.http](src/AuthJwt.Api/AuthJwt.Api.http).

## Archivos clave
| Archivo | Para qué sirve | Qué tocar si lo reutilizo |
|---|---|---|
| [src/AuthJwt.Api/Program.cs](src/AuthJwt.Api/Program.cs) | Arranque en 6 pasos; el orden `UseAuthentication` → `UseAuthorization`. | Tus servicios. |
| [Configuracion/AutenticacionJwtExtensions.cs](src/AuthJwt.Api/Configuracion/AutenticacionJwtExtensions.cs) | Options `Jwt` con `ValidateOnStart`, JwtBearer con `TokenValidationParameters` completo, nombres de claims (`ClaimsJwt`) y la policy `SoloAdmin`. | Policies nuevas en `Politicas` y en el PASO 4. |
| [Configuracion/JwtOptions.cs](src/AuthJwt.Api/Configuracion/JwtOptions.cs) | Emisor, Audiencia, Clave (mínimo 32 bytes) y MinutosExpiracion. | Rango de minutos. |
| [Configuracion/SwaggerConJwtExtensions.cs](src/AuthJwt.Api/Configuracion/SwaggerConJwtExtensions.cs) | Botón Authorize (`AddSecurityDefinition` + `AddSecurityRequirement`). | El título. |
| [Application/TokenService.cs](src/AuthJwt.Api/Application/TokenService.cs) | Crea el JWT HS256 con `sub`, `email`, `name`, `role`, `jti` y vencimiento; usa `TimeProvider` para poder probarlo. | Claims propios. |
| [Application/UsuarioService.cs](src/AuthJwt.Api/Application/UsuarioService.cs) | Registro (rol Usuario, email normalizado), login con `VerifyHashedPassword` y `SuccessRehashNeeded`, listar y cambiar rol. | Reglas de negocio. |
| [Application/UsuarioDtos.cs](src/AuthJwt.Api/Application/UsuarioDtos.cs) | DTOs con validaciones; el de registro NO tiene `Rol`. | Política de contraseñas. |
| [Controllers/AuthController.cs](src/AuthJwt.Api/Controllers/AuthController.cs) | `[Authorize]` en la clase y `[AllowAnonymous]` en registro y login; `yo` devuelve los claims. | Rutas. |
| [Controllers/UsuariosController.cs](src/AuthJwt.Api/Controllers/UsuariosController.cs) | Las dos formas: `Policy = "SoloAdmin"` y `Roles = "Admin"`. | Tus endpoints de Admin. |
| [Controllers/CuentasController.cs](src/AuthJwt.Api/Controllers/CuentasController.cs) | Recurso de ejemplo con `[Authorize]` (cualquier rol). | Cámbialo por tus controllers. |
| [Infrastructure/BaseDeDatosExtensions.cs](src/AuthJwt.Api/Infrastructure/BaseDeDatosExtensions.cs) | Switch Sqlite/SqlServer, `EnsureCreated` y Admin inicial desde `AdminInicial`. | Nada; los datos van en la configuración. |
| [appsettings.json](src/AuthJwt.Api/appsettings.json) / [appsettings.Development.json](src/AuthJwt.Api/appsettings.Development.json) | `Jwt` sin la clave / clave de desarrollo y Admin inicial. | Valores de tu entorno. |
| [tests/AuthJwt.Api.Tests/](tests/AuthJwt.Api.Tests/) | 29 tests: integración con `WebApplicationFactory` + SQLite en memoria y unitarios del `TokenService`. | Tus casos. |

### 401 vs 403
| Código | Significa | Cuándo sale aquí |
|---|---|---|
| 401 Unauthorized | "No sé quién eres": falta el token o no sirve (vencido, otra clave, alterado, otro emisor). Va con `WWW-Authenticate: Bearer`. | Sin token, token malo o login con credenciales malas. |
| 403 Forbidden | "Sé quién eres, pero no puedes": el token es válido y no tiene el rol o la policy. | Un Usuario llama a `GET api/usuarios` o `PUT api/usuarios/{id}/rol`. |

El front reacciona distinto: con 401 manda al login; con 403 muestra "no tienes permiso" (volver a hacer login no lo arregla).

### Qué lleva el token (y por qué no es secreto)
Un JWT son tres partes en Base64Url separadas por puntos: `header.payload.firma`. Este es el payload real de un login de esta API (se lee en jwt.io o decodificando el Base64Url, sin la clave):

```json
{ "aud": "AuthJwt.Clientes", "iss": "AuthJwt.Api", "exp": 1796307730, "iat": 1796304130, "nbf": 1796304130,
  "sub": "2", "email": "ana.perez@banco.local", "name": "Ana Pérez", "role": "Usuario", "jti": "7eabed83-8630-4573-b02b-fbfb5e0fb769" }
```

| Claim | Qué es |
|---|---|
| `sub` | Id del usuario. |
| `email`, `name` | Datos para mostrar; `name` es `User.Identity.Name`. |
| `role` | Lo que revisan `[Authorize(Roles = ...)]` y `User.IsInRole(...)` (`RoleClaimType = "role"`). |
| `jti` | Id único del token (sirve para una lista de revocados). |
| `iss`, `aud` | Quién lo emitió y para quién; la API rechaza otros valores. |
| `iat`, `nbf`, `exp` | Emitido, válido desde y vence (segundos Unix, UTC). |

- El payload NO está cifrado, solo codificado: nunca pongas contraseñas, saldos ni datos sensibles. Lo prueba el test `Generar_PayloadSinCifrar_SeLeeConBase64SinLaClave`.
- La firma (HMAC-SHA256 con `Jwt:Clave`) impide cambiarlo: si alguien edita `"role":"Usuario"` por `"Admin"`, la firma deja de cuadrar y la API responde 401 (test `GetUsuarios_TokenDeUsuarioConElRolCambiadoAMano_Devuelve401`).
- Con `MapInboundClaims = false` los claims llegan con estos nombres cortos; sin eso .NET los renombra (`role` pasa a `http://schemas.microsoft.com/ws/2008/06/identity/claims/role`).

### Contraseñas: PasswordHasher, BCrypt y por qué nunca SHA256 o MD5 sin sal
`PasswordHasher<Usuario>` (Microsoft.Extensions.Identity.Core 8.0.34) usa PBKDF2 con HMAC-SHA512, 100,000 iteraciones y una sal aleatoria de 16 bytes por usuario. El hash guardado (84 caracteres, empieza con `AQAAAA`) ya trae la versión, las iteraciones y la sal, así que no hace falta otra columna. `VerifyHashedPassword` devuelve:
- `Success`: entra.
- `SuccessRehashNeeded`: la contraseña es correcta pero el hash es de un formato viejo (menos iteraciones, SHA1/SHA256): se recalcula y se guarda en ese momento, que es el único en que tenemos la contraseña (test `Login_HashConMenosIteraciones_EntraYActualizaElHash`).
- `Failed`: 401.

Alternativa con BCrypt.Net-Next 4.0.3 (sin Identity):
```csharp
// dotnet add package BCrypt.Net-Next --version 4.0.3
usuario.PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password, workFactor: 12);   // la sal va dentro del hash ($2a$12$...)
var ok = BCrypt.Net.BCrypt.Verify(dto.Password, usuario.PasswordHash);
var subir = BCrypt.Net.BCrypt.PasswordNeedsRehash(usuario.PasswordHash, 12);            // equivalente a SuccessRehashNeeded
```

Por qué nunca `SHA256(password)` ni `MD5(password)`:
- Son rápidos a propósito: una GPU prueba miles de millones por segundo, así que un diccionario rompe casi todas las contraseñas de una base filtrada. PBKDF2 y BCrypt son lentos a propósito (iteraciones / work factor).
- Sin sal, la misma contraseña da el mismo hash: se ve quiénes comparten contraseña y sirven las tablas precalculadas (rainbow tables). Con sal, dos usuarios con `Clave12345` tienen hashes distintos (test `Registro_MismaContrasenaDosUsuarios_GuardaHashesDistintosPorLaSal`).
- MD5 y SHA1 además tienen colisiones conocidas. El cifrado reversible (AES) tampoco sirve: quien tenga la clave lee todas las contraseñas.

### Dónde guardar el token en el frontend
| Dónde | A favor | En contra |
|---|---|---|
| Memoria (estado de React, servicio de Angular) | Un script inyectado lo tiene más difícil; no viaja solo. | Se pierde al recargar la página (se arregla con refresh token en cookie). |
| `localStorage` | Lo más simple; sobrevive a recargas y pestañas. | Cualquier script inyectado (XSS) lo lee y se lo lleva. |
| `sessionStorage` | Igual de simple; se borra al cerrar la pestaña. | El mismo riesgo de XSS. |
| Cookie `HttpOnly` + `Secure` + `SameSite` | JavaScript no la puede leer. | El navegador la manda sola: hay que cuidarse de CSRF, y la API tiene que leer el token de la cookie. |

En la prueba: `localStorage` o memoria, diciendo el riesgo en voz alta. En producción: access token corto en memoria y refresh token en cookie `HttpOnly`. El header se agrega en un solo lugar (interceptor de Angular o una función `fetch` propia en React) y un 401 manda al login. Siempre HTTPS: quien vea el token puede usarlo hasta que venza.

### Refresh tokens (solo explicado, no está implementado)
1. El login devuelve dos tokens: el access token (JWT corto, 5 a 15 minutos) y un refresh token (texto aleatorio largo, de días), que NO es un JWT.
2. El refresh token se guarda en la base (mejor su hash), con usuario, vencimiento y si está revocado.
3. Cuando el access token vence (401), el front llama a `POST api/auth/refresh` con el refresh token; la API lo busca, revisa que no esté vencido ni revocado y entrega un access token nuevo.
4. Rotación: cada refresh entrega también un refresh token nuevo y revoca el anterior; si alguien usa uno ya revocado, se revocan todos los del usuario (señal de robo).
5. Logout y "cerrar sesión en todos lados" = revocar los refresh tokens. Un JWT ya emitido no se puede "borrar": por eso el access token dura poco.

### Agregarlo a una API que ya existe (paso a paso, versión mínima)
Si no hay tiempo de copiar las carpetas, esto es lo indispensable en `Program.cs` (los `using` son `System.Text`, `System.Security.Claims`, `Microsoft.AspNetCore.Authentication.JwtBearer`, `Microsoft.IdentityModel.Tokens` y `Microsoft.IdentityModel.JsonWebTokens`):

```csharp
// 1) Antes de builder.Build(): leer la sección Jwt y registrar JwtBearer.
var jwt = builder.Configuration.GetSection("Jwt");
var clave = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt["Clave"]!));   // 32 bytes o más
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(o =>
{
    o.MapInboundClaims = false;
    o.TokenValidationParameters = new TokenValidationParameters
    {
        ValidIssuer = jwt["Emisor"], ValidAudience = jwt["Audiencia"], IssuerSigningKey = clave,
        ClockSkew = TimeSpan.FromSeconds(30), RoleClaimType = "role", NameClaimType = "name"
    };
});
builder.Services.AddAuthorization(o => o.AddPolicy("SoloAdmin", p => p.RequireRole("Admin")));

// 2) Después de builder.Build(), antes de MapControllers(): primero autenticación, después autorización.
app.UseAuthentication();
app.UseAuthorization();

// 3) En el login, después de verificar la contraseña: emitir el token.
var token = new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
{
    Issuer = jwt["Emisor"], Audience = jwt["Audiencia"], Expires = DateTime.UtcNow.AddMinutes(60),
    Subject = new ClaimsIdentity([new Claim("sub", usuario.Id.ToString()), new Claim("role", usuario.Rol)]),
    SigningCredentials = new SigningCredentials(clave, SecurityAlgorithms.HmacSha256)
});

// 4) [Authorize] en los controllers, [AllowAnonymous] en login y registro, [Authorize(Roles = "Admin")] donde toque.
```

Para cerrar todo por defecto (y abrir solo lo marcado con `[AllowAnonymous]`): `o.FallbackPolicy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build();` dentro de `AddAuthorization`.

### La clave en producción
`Jwt:Clave` está en `appsettings.Development.json` solo para desarrollo. En producción va en la variable de entorno `Jwt__Clave` (doble guion bajo = `:`), en user-secrets (solo se leen en Development) o en un gestor de secretos como Azure Key Vault. Si la clave se filtra, cualquiera fabrica tokens de Admin: se cambia la clave y todos los tokens emitidos dejan de servir.

## Si da error
| Error | Causa | Solución |
|---|---|---|
| Al arrancar: `OptionsValidationException: Jwt:Clave debe tener al menos 32 bytes (256 bits) para HS256.` (o `Falta Jwt:Clave`) | La clave es corta o no existe; fuera de Development no se lee `appsettings.Development.json`. | Definir `Jwt__Clave` con 32 bytes o más. Es a propósito: mejor que no arranque. |
| Al hacer login: `IDX10720: Unable to create KeyedHashAlgorithm for algorithm 'HS256', the key size must be greater than: '256' bits, key has '160' bits.` (con menos de 16 bytes: `IDX10653 ... requires a key size of at least '128' bits`) | Clave de menos de 32 bytes sin la validación de Options. | Clave más larga; dejar el `.Validate(...)` de `AddAutenticacionJwt`. |
| `InvalidOperationException: No authenticationScheme was specified, and there was no DefaultChallengeScheme found.` | Se usa `[Authorize]` sin `AddAuthentication().AddJwtBearer()`. | `builder.Services.AddAutenticacionJwt(builder.Configuration);` |
| 401 con un token bueno y solo `WWW-Authenticate: Bearer` (sin `error=`) | `app.UseAuthorization()` está antes de `app.UseAuthentication()`, o la cabecera no trae `Bearer `. | `UseAuthentication()` primero; cabecera `Authorization: Bearer eyJ...`. |
| 401 con `error_description="The signature key was not found"` | Token firmado con otra clave (se cambió `Jwt:Clave`, viene de otro entorno o lo alteraron). | Volver a hacer login con la API actual. |
| 401 con `error_description="The token expired at '12/03/2026 12:23:01'"` | Pasaron `MinutosExpiracion` (más los 30 s de `ClockSkew`). | Login de nuevo (o refresh token). |
| 401 con `error_description="The issuer 'OtroSistema' is invalid"` o `"The audience 'OtraApi' is invalid"` | `Emisor`/`Audiencia` del token no son los de la configuración de la API. | Mismos valores al emitir y al validar. |
| Swagger responde 401 con `Bearer error="invalid_token"` sin descripción | En Authorize se pegó `Bearer eyJ...`; Swagger ya agrega `Bearer` y manda `Bearer Bearer eyJ...`. | Pegar solo el token. |
| 403 con un token de Admin | El rol se compara exacto (`"admin"` no es `"Admin"`) o `RoleClaimType` no coincide con el nombre del claim del token. | Usar las constantes de `Roles` y `RoleClaimType = "role"` con `MapInboundClaims = false`. |
| Al arrancar: `Unable to resolve service for type 'Microsoft.AspNetCore.Identity.IPasswordHasher`1[AuthJwt.Api.Domain.Usuario]' while attempting to activate 'AuthJwt.Api.Application.UsuarioService'.` | Falta registrar el hasher. | `builder.Services.AddSingleton<IPasswordHasher<Usuario>, PasswordHasher<Usuario>>();` |

## Cómo lo explico al evaluador
- Las contraseñas nunca se guardan: uso `PasswordHasher` de Identity (PBKDF2 con sal aleatoria y 100,000 iteraciones); en el login comparo contra el hash y, si el formato es viejo, lo recalculo (`SuccessRehashNeeded`).
- El login responde 401 con el mismo mensaje si el email no existe o si la contraseña está mal, para no revelar qué emails están registrados; el registro siempre crea rol Usuario aunque el JSON diga otra cosa.
- El token es un JWT HS256 de 60 minutos con `sub`, `email`, `name` y `role`; la API valida emisor, audiencia, vencimiento (30 s de tolerancia), firma y algoritmo, y la clave sale de Options validadas al arrancar (en producción, de una variable de entorno).
- 401 es "no sé quién eres" y 403 "sé quién eres pero no puedes"; pido roles con `[Authorize(Roles = "Admin")]` y con una policy con nombre, que se cambia en un solo lugar. Los 29 tests cubren token vencido, con otra clave y alterado.

## Comandos
```bash
cd 26-auth-jwt
dotnet build AuthJwt.sln
dotnet test AuthJwt.sln                          # 29 tests (SQLite en memoria)
dotnet test --filter "FullyQualifiedName~TokenServiceTests"

dotnet run --project src/AuthJwt.Api             # http://localhost:5260/swagger con SQLite (crea auth.db)
dotnet run --project src/AuthJwt.Api -- --Database:Provider=SqlServer   # contra LocalDB (AuthJwt26Db)

# Clave fuera de los archivos
node -e "console.log(require('crypto').randomBytes(48).toString('base64'))"    # generar una clave
dotnet user-secrets init --project src/AuthJwt.Api
dotnet user-secrets set "Jwt:Clave" "<clave de 32 bytes o más>" --project src/AuthJwt.Api
$env:Jwt__Clave = "<clave>"                      # PowerShell; en Linux o Docker: Jwt__Clave=<clave>
```
