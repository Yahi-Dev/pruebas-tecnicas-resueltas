// PARA USAR ESTE ARCHIVO
// Qué hace: estado de cuenta en JSON, Excel y PDF filtrado por fechas, y la lista de cuentas para la página.
//   GET api/cuentas
//   GET api/cuentas/{id}/estado-cuenta?desde=2026-01-01&hasta=2026-03-31          -> JSON (para revisar los números)
//   GET api/cuentas/{id}/estado-cuenta/excel?desde=2026-01-01&hasta=2026-03-31    -> descarga .xlsx
//   GET api/cuentas/{id}/estado-cuenta/pdf?desde=2026-01-01&hasta=2026-03-31      -> descarga .pdf
// Dónde va: Controllers/
// Depende de: EstadoCuentaService, RangoFechas, ExcelEstadoCuenta y PdfEstadoCuenta.
// OJO: RangoFechas se valida solo gracias a [ApiController]. Si falta una fecha, desde > hasta o el período pasa de un año,
//      responde 400 sin entrar a la acción; por eso aquí rango.Desde y rango.Hasta siempre tienen valor.

using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Reportes.Api.Cuentas;
using Reportes.Api.EstadosCuenta;
using Reportes.Api.Exportacion;

namespace Reportes.Api.Controllers;

[ApiController]
[Route("api/cuentas")]
public class CuentasController : ControllerBase
{
    private readonly ICuentasRepositorio _repositorio;
    private readonly EstadoCuentaService _servicio;

    public CuentasController(ICuentasRepositorio repositorio, EstadoCuentaService servicio)
    {
        _repositorio = repositorio;
        _servicio = servicio;
    }

    [HttpGet]
    public IEnumerable<CuentaResumen> Listar() =>
        _repositorio.ListarCuentas().Select(c => new CuentaResumen(c.Id, c.Numero, c.Titular, c.Moneda));

    [HttpGet("{id:int}/estado-cuenta")]
    [ProducesResponseType<EstadoCuenta>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public IActionResult Consultar(int id, [FromQuery] RangoFechas rango)
    {
        var estado = _servicio.Generar(id, rango.Desde!.Value, rango.Hasta!.Value);
        if (estado is null)
            return CuentaNoEncontrada(id);

        return Ok(estado);
    }

    [HttpGet("{id:int}/estado-cuenta/excel")]
    public IActionResult DescargarExcel(int id, [FromQuery] RangoFechas rango)
    {
        var estado = _servicio.Generar(id, rango.Desde!.Value, rango.Hasta!.Value);
        if (estado is null)
            return CuentaNoEncontrada(id);

        // File(bytes, tipo, nombre) agrega "Content-Disposition: attachment; filename=...": el navegador lo descarga
        // con ese nombre en vez de intentar mostrarlo.
        return File(ExcelEstadoCuenta.Generar(estado), ExcelEstadoCuenta.ContentType, NombreArchivo(estado, "xlsx"));
    }

    [HttpGet("{id:int}/estado-cuenta/pdf")]
    public IActionResult DescargarPdf(int id, [FromQuery] RangoFechas rango)
    {
        var estado = _servicio.Generar(id, rango.Desde!.Value, rango.Hasta!.Value);
        if (estado is null)
            return CuentaNoEncontrada(id);

        // OJO: sin el nombre, File(bytes, tipo) no manda Content-Disposition y el navegador abre el PDF en la pestaña.
        return File(PdfEstadoCuenta.Generar(estado), PdfEstadoCuenta.ContentType, NombreArchivo(estado, "pdf"));
    }

    // CAMBIA AQUÍ: el nombre del archivo, por ejemplo estado-cuenta-1001-0001-20260101-20260331.xlsx
    private static string NombreArchivo(EstadoCuenta estado, string extension)
    {
        var desde = estado.Desde.ToString("yyyyMMdd", CultureInfo.InvariantCulture);
        var hasta = estado.Hasta.ToString("yyyyMMdd", CultureInfo.InvariantCulture);
        return $"estado-cuenta-{estado.NumeroCuenta}-{desde}-{hasta}.{extension}";
    }

    private ObjectResult CuentaNoEncontrada(int id) =>
        Problem(statusCode: StatusCodes.Status404NotFound, title: "Cuenta no encontrada", detail: $"No existe la cuenta con id {id}.");
}
