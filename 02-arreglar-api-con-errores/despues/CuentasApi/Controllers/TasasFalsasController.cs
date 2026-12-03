// PARA USAR ESTE ARCHIVO
// Qué hace: servicio de tasas de cambio falso dentro de la misma API, para probar sin internet.
// Dónde va: Controllers/
// Depende de: TasaDto.
// Registrar: no hace falta, lo encuentra app.MapControllers().

using CuentasApi.Dtos;
using Microsoft.AspNetCore.Mvc;

namespace CuentasApi.Controllers;

// CAMBIA AQUÍ: bórralo cuando tengas el servicio real y pon su URL en "TasaCambio:UrlBase" de appsettings.json.
// VA CONECTADO CON: Services/TasaCambioService.cs, que llama a GET api/tasas-falsas/usd.
[ApiController]
[Route("api/tasas-falsas")]
public class TasasFalsasController : ControllerBase
{
    [HttpGet("usd")]
    public ActionResult<TasaDto> Usd() => Ok(new TasaDto("USD", 60.50m, DateTime.UtcNow));
}
