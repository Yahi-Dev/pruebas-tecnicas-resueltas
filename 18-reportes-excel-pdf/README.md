# 18 - Estado de cuenta en Excel y PDF

API que genera el estado de cuenta de una cuenta bancaria, filtrado por fechas, en Excel (ClosedXML) y en PDF (QuestPDF). Una página web simple permite descargarlo desde el navegador. El cálculo vive en un solo servicio (saldo inicial, saldo corrido y totales) y cada formato solo lo dibuja. Los datos están en memoria para no distraer del tema; el repositorio trae comentadas las consultas equivalentes con EF Core.

## Enunciado

> Los usuarios necesitan descargar el estado de cuenta de una cuenta en Excel y en PDF, filtrado por fechas:
> - `GET api/cuentas/{id}/estado-cuenta/excel?desde=...&hasta=...` y `.../pdf` en el puerto 5180. Devuelven el archivo con el nombre `estado-cuenta-<cuenta>-<periodo>.xlsx|pdf`.
> - El estado de cuenta tiene saldo inicial, los débitos y créditos del período, el saldo después de cada movimiento y los totales.
> - Si el rango es inválido (desde posterior a hasta, o más de un año), responde 400. Si la cuenta no existe, 404.
> - Excel con ClosedXML: encabezado en negrita, montos con formato `#,##0.00`, columnas ajustadas, fila de totales y encabezado inmovilizado.
> - PDF con QuestPDF: datos de la cuenta, tabla de movimientos, totales y número de página.
> - Una página web con un formulario de fechas y botones para descargar.
> - Pruebas: filas y totales del Excel, firma del PDF, content-type y nombre de archivo de los endpoints, y 400 por rango inválido.

## Copiar y pegar en 8 pasos

1. `dotnet new web -n Reportes.Api -f net8.0`.
2. Paquetes: `dotnet add package ClosedXML --version 0.105.1` y `dotnet add package QuestPDF --version 2026.9.2`.
3. Generadores: copia `Exportacion/ExcelEstadoCuenta.cs`, `Exportacion/PdfEstadoCuenta.cs` y `EstadosCuenta/EstadoCuenta.cs` (el record que reciben). Cambia columnas, títulos y formatos donde dice `CAMBIA AQUÍ`.
4. Cálculo: copia `EstadosCuenta/EstadoCuentaService.cs` y `EstadosCuenta/RangoFechas.cs`. Implementa `ICuentasRepositorio` contra tu base; las consultas con EF Core están en el comentario de `CuentasEnMemoria.cs`.
5. `Program.cs`: la línea de licencia de QuestPDF, los registros y `UseDefaultFiles()` + `UseStaticFiles()` para la página.
6. Copia `Controllers/CuentasController.cs` y `wwwroot/index.html`.
7. `dotnet run --project src/Reportes.Api`. Se abre `http://localhost:5180`: elige la cuenta y las fechas, y descarga.
8. Tests: copia `tests/Reportes.Tests` y corre `dotnet test`.

## Archivos clave

| Archivo | Para qué sirve | Qué tocar si lo reutilizo |
|---|---|---|
| [src/Reportes.Api/Program.cs](src/Reportes.Api/Program.cs) | Licencia de QuestPDF, registros, ProblemDetails y archivos estáticos | Registro del repositorio |
| [src/Reportes.Api/Controllers/CuentasController.cs](src/Reportes.Api/Controllers/CuentasController.cs) | Endpoints JSON, Excel y PDF; `File(bytes, tipo, nombre)`; 404 con ProblemDetails | Rutas y nombre del archivo |
| [src/Reportes.Api/EstadosCuenta/EstadoCuentaService.cs](src/Reportes.Api/EstadosCuenta/EstadoCuentaService.cs) | Saldo inicial, saldo corrido y totales del período (intervalo en UTC) | Corte del día si el banco usa hora local |
| [src/Reportes.Api/EstadosCuenta/RangoFechas.cs](src/Reportes.Api/EstadosCuenta/RangoFechas.cs) | Filtro `?desde&hasta` con `[Required]` e `IValidatableObject` (400 automático) | Período máximo y mensajes |
| [src/Reportes.Api/EstadosCuenta/EstadoCuenta.cs](src/Reportes.Api/EstadosCuenta/EstadoCuenta.cs) | Records `EstadoCuenta` y `LineaEstadoCuenta` que reciben los generadores | Campos |
| [src/Reportes.Api/Exportacion/ExcelEstadoCuenta.cs](src/Reportes.Api/Exportacion/ExcelEstadoCuenta.cs) | ClosedXML: datos de la cuenta, negrita, `#,##0.00`, totales, `FreezeRows`, `AdjustToContents` | Columnas y formatos |
| [src/Reportes.Api/Exportacion/PdfEstadoCuenta.cs](src/Reportes.Api/Exportacion/PdfEstadoCuenta.cs) | QuestPDF: encabezado repetido, tabla con títulos en cada página, totales y "Página X de Y" | Banco, columnas y cultura |
| [src/Reportes.Api/Cuentas/CuentasEnMemoria.cs](src/Reportes.Api/Cuentas/CuentasEnMemoria.cs) | Repositorio en memoria; en el comentario, las mismas consultas con EF Core | Cambiarlo por EF Core o Dapper |
| [src/Reportes.Api/Cuentas/DatosEjemplo.cs](src/Reportes.Api/Cuentas/DatosEjemplo.cs) | 3 cuentas con movimientos de enero a noviembre de 2026 | Datos |
| [src/Reportes.Api/wwwroot/index.html](src/Reportes.Api/wwwroot/index.html) | Formulario de cuenta y fechas; descarga con `fetch` + blob y muestra los errores 400 y 404 | Fechas iniciales |
| [src/Reportes.Api/Reportes.Api.http](src/Reportes.Api/Reportes.Api.http) | Pedidos de prueba (200, 400, 404) | Puerto |
| [tests/Reportes.Tests/DatosDePrueba.cs](tests/Reportes.Tests/DatosDePrueba.cs) | Cuenta de prueba con los resultados calculados a mano | Nada |
| [tests/Reportes.Tests/EstadoCuentaServiceTests.cs](tests/Reportes.Tests/EstadoCuentaServiceTests.cs) | Saldos, totales, bordes del período y reglas del rango | Casos |
| [tests/Reportes.Tests/ReportesTests.cs](tests/Reportes.Tests/ReportesTests.cs) | Lee el Excel de vuelta con ClosedXML y revisa la firma `%PDF` | Celdas esperadas |
| [tests/Reportes.Tests/EstadoCuentaApiTests.cs](tests/Reportes.Tests/EstadoCuentaApiTests.cs) | WebApplicationFactory: content-type, nombre de archivo, totales, 400, 404 y la página | Rutas |

Paquetes: ClosedXML 0.105.1 (licencia MIT) y QuestPDF 2026.9.2 (licencia Community, ver más abajo).

### Cómo se calcula

- **Período**: `[desde 00:00 UTC, día siguiente a hasta 00:00 UTC)`. Con `< día siguiente` entra todo el último día, a cualquier hora; con `<= hasta` se perderían los movimientos posteriores a la medianoche.
- **Saldo inicial**: el saldo de apertura más todos los movimientos anteriores a `desde`. No es el saldo de apertura de la cuenta.
- **Saldo corrido**: cada fila parte del saldo de la anterior (`+ crédito`, `- débito`).
- **Totales**: siempre se cumple `saldo final = saldo inicial - débitos + créditos`, y los tests lo comprueban.

Cuenta `1001-0001` en enero de 2026 (`GET api/cuentas/1/estado-cuenta?desde=2026-01-01&hasta=2026-01-31`): saldo inicial 35,000.00, 9 movimientos, débitos 40,018.60, créditos 65,039.35, saldo final 60,020.75.

### Descargar desde el navegador

- `File(bytes, contentType, nombre)` agrega `Content-Disposition: attachment; filename=estado-cuenta-1001-0001-20260101-20260331.xlsx`, y el navegador guarda el archivo con ese nombre. Sin el nombre no se manda ese header, y el PDF se abre en la pestaña.
- Content-types: `.xlsx` → `application/vnd.openxmlformats-officedocument.spreadsheetml.sheet`, `.pdf` → `application/pdf`, `.csv` → `text/csv`.
- La página lo hace de dos maneras:
  - Con un enlace directo (`<a href="api/cuentas/1/estado-cuenta/pdf?...">`), que es lo más simple.
  - Con `fetch` + `blob` en los botones, que además permite mostrar en la página el mensaje del 400 o del 404 en vez de descargar un JSON.

### ClosedXML y QuestPDF en pocas líneas

```csharp
// Excel
using var libro = new XLWorkbook();
var hoja = libro.Worksheets.Add("Datos");
hoja.Cell(1, 1).Value = "Fecha";
hoja.Cell(1, 2).Value = "Monto";
hoja.Cell(2, 1).Value = new DateTime(2026, 1, 15);
hoja.Cell(2, 2).Value = 1234.5m;                       // número, no texto: Excel puede sumarlo
hoja.Row(1).Style.Font.Bold = true;
hoja.Column(1).Style.DateFormat.Format = "dd/MM/yyyy";
hoja.Column(2).Style.NumberFormat.Format = "#,##0.00";
hoja.SheetView.FreezeRows(1);
hoja.Columns().AdjustToContents();
using var memoria = new MemoryStream();
libro.SaveAs(memoria);
return File(memoria.ToArray(), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "datos.xlsx");
```

```csharp
// PDF (la licencia va una sola vez en Program.cs)
QuestPDF.Settings.License = LicenseType.Community;

var bytes = Document.Create(documento => documento.Page(pagina =>
{
    pagina.Size(PageSizes.Letter);
    pagina.Margin(2, Unit.Centimetre);
    pagina.Header().Text("Estado de cuenta").FontSize(16).Bold();
    pagina.Content().Table(tabla =>
    {
        tabla.ColumnsDefinition(c => { c.RelativeColumn(3); c.RelativeColumn(); });
        tabla.Header(h => { h.Cell().Text("Descripción").Bold(); h.Cell().AlignRight().Text("Monto").Bold(); });
        tabla.Cell().Text("Depósito");
        tabla.Cell().AlignRight().Text(1234.5m.ToString("#,##0.00"));
    });
    pagina.Footer().AlignCenter().Text(t => { t.Span("Página "); t.CurrentPageNumber(); t.Span(" de "); t.TotalPages(); });
})).GeneratePdf();
```

La licencia Community de QuestPDF es gratis para personas, ONG, proyectos de código abierto y empresas con menos de 1 millón de dólares de ingresos al año. Fuera de eso hace falta la Professional o la Enterprise ([questpdf.com/license](https://www.questpdf.com/license)). ClosedXML es MIT, sin condiciones.

## Si da error

| Error | Causa | Solución |
|---|---|---|
| `System.Exception: Please configure the QuestPDF license by setting 'QuestPDF.Settings.License' at application startup.` | Falta la línea de la licencia (o un test llama al generador sin pasar por `Program.cs`) | `QuestPDF.Settings.License = LicenseType.Community;` al arrancar y en el constructor del test |
| `415 Unsupported Media Type` en un GET | Al parámetro `RangoFechas rango` le falta `[FromQuery]`: con `[ApiController]`, una clase sin atributo se lee del body | `[FromQuery] RangoFechas rango` |
| `GET /` responde 404, pero `/index.html` sí abre | Falta `app.UseDefaultFiles()`, o está después de `UseStaticFiles()` | `app.UseDefaultFiles();` y luego `app.UseStaticFiles();` |
| `System.ArgumentException: sheetName '...' is invalid - character count MUST be greater than or equal to 1 and less than or equal to 31` o `Invalid char (/) found at index (5) in sheet name 'Enero/Marzo'` | El nombre de la hoja de Excel pasa de 31 caracteres o lleva `: \ / ? * [ ]` | Un nombre corto y fijo; el período va dentro de la hoja |
| `QuestPDF.Drawing.Exceptions.DocumentLayoutException: The provided document content contains conflicting size constraints. For example, some elements may require more space than is available.` | Algo no cabe en la página, por ejemplo `ConstantColumn` que suman más que el ancho, o una imagen o texto con tamaño fijo grande | Usa `RelativeColumn` y tamaños menores. En desarrollo, `QuestPDF.Settings.EnableDetailedLayoutErrors = true` dice qué elemento es |
| ``Unable to resolve service for type 'System.Collections.Generic.IReadOnlyList`1[Reportes.Api.Cuentas.Cuenta]' while attempting to activate 'Reportes.Api.Cuentas.CuentasEnMemoria'.`` | Se registró con `AddSingleton<ICuentasRepositorio, CuentasEnMemoria>()` y el contenedor no sabe crear las listas | `AddSingleton<ICuentasRepositorio>(CuentasEnMemoria.ConDatosDeEjemplo())` |
| 400 con `"errors": {"Desde": ["The value '2026-13-01' is not valid for Desde."]}` | La fecha no existe o no viene como `yyyy-MM-dd` | Manda `yyyy-MM-dd` (el `<input type="date">` ya lo hace) |
| El PDF se abre en la pestaña en vez de descargarse | `File(bytes, "application/pdf")` sin el tercer parámetro: no hay `Content-Disposition: attachment` | `File(bytes, "application/pdf", "nombre.pdf")` |
| Excel marca los montos con un triángulo verde, "Número almacenado como texto", y no los suma | Se escribió `monto.ToString("N2")` en la celda | Escribe el `decimal` y dale formato con `Style.NumberFormat.Format = "#,##0.00"` |

## Cómo lo explico al evaluador

- Separé el cálculo de los formatos: `EstadoCuentaService` arma un `EstadoCuenta` con saldo inicial, saldo corrido y totales, y los generadores de Excel y PDF solo lo dibujan. Así los números son los mismos en JSON, Excel y PDF, y el cálculo se prueba sin abrir archivos.
- El saldo inicial es el saldo justo antes del período, y el período es un intervalo semiabierto en UTC para no perder los movimientos del último día. Los tests cubren los bordes y la regla `saldo final = inicial - débitos + créditos`.
- La validación del rango está en el modelo del query string con `[Required]` e `IValidatableObject`, así `[ApiController]` responde 400 con ValidationProblemDetails antes de entrar a la acción. La cuenta inexistente es un 404 con ProblemDetails.
- El controller devuelve `File(bytes, contentType, nombre)`, que manda `Content-Disposition: attachment`: el navegador descarga con el nombre correcto. En los tests leo el Excel de vuelta con ClosedXML para verificar filas y totales, y del PDF reviso la firma `%PDF`.

## Comandos

```bash
dotnet restore
dotnet build
dotnet test                                    # 25 tests: cálculo, reglas del rango, Excel leído de vuelta, PDF y endpoints
dotnet run --project src/Reportes.Api          # http://localhost:5180 (página de descarga)

# Descargar con curl: -OJ guarda con el nombre que manda Content-Disposition (en PowerShell: curl.exe)
curl -OJ "http://localhost:5180/api/cuentas/1/estado-cuenta/excel?desde=2026-01-01&hasta=2026-03-31"
curl -OJ "http://localhost:5180/api/cuentas/1/estado-cuenta/pdf?desde=2026-01-01&hasta=2026-12-31"
curl -i "http://localhost:5180/api/cuentas/1/estado-cuenta/pdf?desde=2026-03-01&hasta=2026-01-31"    # 400
curl "http://localhost:5180/api/cuentas/1/estado-cuenta?desde=2026-01-01&hasta=2026-01-31"           # JSON

# Paquetes
dotnet add package ClosedXML --version 0.105.1
dotnet add package QuestPDF --version 2026.9.2
```
