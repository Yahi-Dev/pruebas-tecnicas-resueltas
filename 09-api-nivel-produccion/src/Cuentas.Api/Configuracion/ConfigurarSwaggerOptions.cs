// PARA USAR ESTE ARCHIVO
// Qué hace: crea un documento de Swagger por cada versión de la API (v1, v2...), así Swagger muestra la versión.
// Dónde va: Configuracion/
// Depende de: Asp.Versioning.Mvc.ApiExplorer (IApiVersionDescriptionProvider) y Swashbuckle.AspNetCore.
// Registrar: services.ConfigureOptions<ConfigurarSwaggerOptions>(); (ya está en AddVersionadoConSwagger)

using Asp.Versioning.ApiExplorer;
using Microsoft.Extensions.Options;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace Cuentas.Api.Configuracion;

public sealed class ConfigurarSwaggerOptions(IApiVersionDescriptionProvider proveedor) : IConfigureOptions<SwaggerGenOptions>
{
    public void Configure(SwaggerGenOptions opciones)
    {
        foreach (var descripcion in proveedor.ApiVersionDescriptions)
        {
            opciones.SwaggerDoc(descripcion.GroupName, new OpenApiInfo
            {
                // CAMBIA AQUÍ: título y descripción de tu API.
                Title = "API de Cuentas",
                Version = descripcion.ApiVersion.ToString(),
                Description = descripcion.IsDeprecated
                    ? "Esta versión está obsoleta."
                    : "Cuentas bancarias con paginación, filtros, caché, rate limiting y errores ProblemDetails."
            });
        }
    }
}
