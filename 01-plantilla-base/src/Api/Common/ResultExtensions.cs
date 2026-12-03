// PARA USAR ESTE ARCHIVO
// Qué hace: traduce un Error del patrón Result a la respuesta HTTP con ProblemDetails (400, 404, 409).
// Dónde va: src/Api/Common/
// Depende de: Application/Common/Result.cs
// Registrar: nada. Se usa en los controllers: return this.Problema(resultado.Error!);

using Application.Common;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace Api.Common;

public static class ResultExtensions
{
    public static IActionResult Problema(this ControllerBase controller, Error error)
    {
        switch (error.Tipo)
        {
            case TipoError.Validacion:
                // Mismo formato que la validación automática de [ApiController]: { "errors": { "Nombre": ["..."] } }
                var modelState = new ModelStateDictionary();
                foreach (var (campo, mensajes) in error.Detalles ?? new Dictionary<string, string[]>())
                {
                    foreach (var mensaje in mensajes)
                        modelState.AddModelError(campo, mensaje);
                }
                return controller.ValidationProblem(modelState);

            case TipoError.NoEncontrado:
                return controller.Problem(title: "No encontrado", detail: error.Mensaje, statusCode: StatusCodes.Status404NotFound);

            case TipoError.Conflicto:
                return controller.Problem(title: "Conflicto", detail: error.Mensaje, statusCode: StatusCodes.Status409Conflict);

            // CAMBIA AQUÍ: si agregas un TipoError nuevo (ej. ReglaDeNegocio -> 422), tradúcelo aquí.
            default:
                return controller.Problem(title: "Error", detail: error.Mensaje, statusCode: StatusCodes.Status500InternalServerError);
        }
    }
}
