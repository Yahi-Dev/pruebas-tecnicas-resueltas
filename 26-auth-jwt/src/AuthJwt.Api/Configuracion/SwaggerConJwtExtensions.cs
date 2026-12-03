// PARA USAR ESTE ARCHIVO
// Qué hace: Swagger con el botón "Authorize": pegas el token una vez y Swagger lo manda en todas las peticiones.
// Dónde va: Configuracion/
// Depende de: Swashbuckle.AspNetCore 6.9.0.
// Registrar: builder.Services.AddSwaggerConJwt(); y app.UseSwagger(); app.UseSwaggerUI(); en Program.cs

using Microsoft.OpenApi.Models;

namespace AuthJwt.Api.Configuracion;

public static class SwaggerConJwtExtensions
{
    public static IServiceCollection AddSwaggerConJwt(this IServiceCollection services)
    {
        services.AddEndpointsApiExplorer();
        services.AddSwaggerGen(opciones =>
        {
            // CAMBIA AQUÍ: título de tu API.
            opciones.SwaggerDoc("v1", new OpenApiInfo { Title = "Auth JWT", Version = "v1" });

            // PASO 1: el esquema "Bearer" es el que pinta el botón Authorize.
            // OJO: con Type = Http y Scheme = "bearer" se pega SOLO el token; Swagger le agrega "Bearer " delante.
            opciones.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
            {
                Type = SecuritySchemeType.Http,
                Scheme = "bearer",
                BearerFormat = "JWT",
                In = ParameterLocation.Header,
                Name = "Authorization",
                Description = "Pega el token que devuelve POST /api/auth/login (sin la palabra Bearer)."
            });

            // PASO 2: el requisito hace que Swagger mande la cabecera Authorization en cada endpoint.
            // VA CONECTADO CON: el Id "Bearer" de AddSecurityDefinition; si no coinciden, el candado no manda nada.
            opciones.AddSecurityRequirement(new OpenApiSecurityRequirement
            {
                [new OpenApiSecurityScheme
                {
                    Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
                }] = Array.Empty<string>()
            });
        });

        return services;
    }
}
