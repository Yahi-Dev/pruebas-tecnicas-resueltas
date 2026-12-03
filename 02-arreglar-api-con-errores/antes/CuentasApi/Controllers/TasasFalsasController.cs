// PARA USAR ESTE ARCHIVO
// Qué hace: servicio de tasas de cambio falso dentro de la misma API, para probar sin internet.
// Dónde va: Controllers/
// Depende de: TasaDto.
// Registrar: no hace falta, lo encuentra app.MapControllers().

using CuentasApi.Dtos;
using Microsoft.AspNetCore.Mvc;

namespace CuentasApi.Controllers;

[ApiController]
[Route("api/tasas-falsas")]
public class TasasFalsasController : ControllerBase
{
    [HttpGet("usd")]
    public ActionResult<TasaDto> Usd() => Ok(new TasaDto("USD", 60.50m, DateTime.UtcNow));
}
