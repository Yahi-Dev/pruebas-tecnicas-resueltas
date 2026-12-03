# 17 - CRUD de clientes con ASP.NET Core MVC y Razor

Mantenimiento de clientes con controllers y vistas Razor (no una API). Tiene ViewModels con DataAnnotations y una validación propia, y la cédula duplicada se valida en el servidor. El listado trae búsqueda y paginación, los mensajes de éxito van con TempData, todos los POST llevan antiforgery y el navegador valida con jQuery Validation por CDN. Usa EF Core con SQLite, o SQL Server cambiando una línea. Al final están las diferencias con ASP.NET MVC 5 de .NET Framework, para cuando toque un sistema viejo.

## Enunciado

> La prueba puede pedir una aplicación web con vistas en vez de una API. Construye un mantenimiento de clientes con ASP.NET Core MVC:
> - Cliente: Id, Nombre, Apellido, Cédula (única, 11 dígitos con o sin guiones), Email, Teléfono, FechaNacimiento y Activo.
> - Listado con búsqueda y paginación; crear, editar, ver detalle y eliminar con confirmación.
> - Validación en el modelo (obligatorios, largos, correo, formato de cédula y mayor de edad) con mensajes en español, en el navegador y en el servidor. La cédula duplicada se valida en el servidor.
> - Layout común con Bootstrap, mensaje de éxito después de guardar y protección antiforgery en los POST.
> - EF Core con SQLite por defecto y opción de SQL Server, en el puerto 5170.
> - Pruebas de integración: el listado responde 200, crear con datos válidos redirige y crear con datos inválidos vuelve al formulario con los errores.

## Copiar y pegar en 8 pasos

1. `dotnet new web -n ClientesMvc -f net8.0`. Es el proyecto vacío: no trae `wwwroot/lib` porque Bootstrap y jQuery van por CDN.
2. Paquetes: `dotnet add package Microsoft.EntityFrameworkCore.Sqlite --version 8.0.34`. Si quieres el switch, agrega también `.SqlServer` con la misma versión.
3. Copia `Models/`, `Validaciones/` y `Data/` de `src/ClientesMvc`. Cambia la entidad, el ViewModel y los mensajes donde dice `CAMBIA AQUÍ`.
4. Copia `Program.cs` y `appsettings.json` (proveedor y cadenas de conexión).
5. Copia `Views/` completo: `_ViewImports.cshtml`, `_ViewStart.cshtml`, `Shared/` y `Clientes/`. La carpeta de vistas se llama como el controller, sin "Controller".
6. Copia `Controllers/ClientesController.cs`, y `HomeController.cs` para la página de error. Si tu campo único es otro, cambia `ValidarCedulaUnicaAsync`.
7. `dotnet run --project src/ClientesMvc` y abre `http://localhost:5170`.
8. Tests: copia `tests/ClientesMvc.Tests`. `Comun/MvcFactory.cs` y `Comun/Formularios.cs` sirven tal cual para cualquier app MVC.

## Archivos clave

| Archivo | Para qué sirve | Qué tocar si lo reutilizo |
|---|---|---|
| [src/ClientesMvc/Program.cs](src/ClientesMvc/Program.cs) | Switch Sqlite/SqlServer, `AddControllersWithViews` con mensajes en español, tildes sin codificar en el HTML, base con semilla y ruta por defecto | Proveedor y controller de inicio de la ruta |
| [src/ClientesMvc/Controllers/ClientesController.cs](src/ClientesMvc/Controllers/ClientesController.cs) | Index con búsqueda y paginación, Create/Edit/Details/Delete, `ModelState`, cédula duplicada con `AddModelError`, TempData y `[ValidateAntiForgeryToken]` | Entidad, `TamanoPagina`, reglas que necesitan la base |
| [src/ClientesMvc/Models/ClienteFormViewModel.cs](src/ClientesMvc/Models/ClienteFormViewModel.cs) | DataAnnotations (`Required`, `StringLength`, `EmailAddress`, `RegularExpression`, `MayorDeEdad`) y mapeo manual con la entidad | Campos, reglas y mensajes |
| [src/ClientesMvc/Models/Cliente.cs](src/ClientesMvc/Models/Cliente.cs) | Entidad de la tabla Clientes | Campos |
| [src/ClientesMvc/Validaciones/MayorDeEdadAttribute.cs](src/ClientesMvc/Validaciones/MayorDeEdadAttribute.cs) | Validación propia: un `ValidationAttribute` | La regla |
| [src/ClientesMvc/Validaciones/Cedulas.cs](src/ClientesMvc/Validaciones/Cedulas.cs) | Patrón de la cédula; la normaliza (sin guiones) y la formatea (con guiones) | Formato del documento |
| [src/ClientesMvc/Data/AppDbContext.cs](src/ClientesMvc/Data/AppDbContext.cs) | Tabla, largos e índice único de la cédula | Entidades |
| [src/ClientesMvc/Data/DatosSemilla.cs](src/ClientesMvc/Data/DatosSemilla.cs) | 12 clientes de ejemplo si la tabla está vacía | Datos |
| [src/ClientesMvc/Views/Shared/_Layout.cshtml](src/ClientesMvc/Views/Shared/_Layout.cshtml) | Bootstrap y jQuery por CDN, menú, alerta con `TempData["Exito"]` y sección `Scripts` | Nombre de la app y menú |
| [src/ClientesMvc/Views/Shared/_ValidationScriptsPartial.cshtml](src/ClientesMvc/Views/Shared/_ValidationScriptsPartial.cshtml) | jQuery Validation + unobtrusive por CDN | Nada |
| [src/ClientesMvc/Views/Clientes/Index.cshtml](src/ClientesMvc/Views/Clientes/Index.cshtml) | Búsqueda por GET, tabla y paginación | Columnas |
| [src/ClientesMvc/Views/Clientes/_Formulario.cshtml](src/ClientesMvc/Views/Clientes/_Formulario.cshtml) | Campos que comparten Create y Edit: label + input + mensaje | Un bloque por campo |
| [Create](src/ClientesMvc/Views/Clientes/Create.cshtml), [Edit](src/ClientesMvc/Views/Clientes/Edit.cshtml), [Details](src/ClientesMvc/Views/Clientes/Details.cshtml), [Delete](src/ClientesMvc/Views/Clientes/Delete.cshtml) | Formularios, ficha y confirmación de borrado | Títulos y textos |
| [src/ClientesMvc/Views/_ViewImports.cshtml](src/ClientesMvc/Views/_ViewImports.cshtml) | `@using` de todas las vistas y `@addTagHelper` | Namespaces |
| [tests/ClientesMvc.Tests/Comun/MvcFactory.cs](tests/ClientesMvc.Tests/Comun/MvcFactory.cs) | Levanta la app en memoria con SQLite `:memory:` | Nada |
| [tests/ClientesMvc.Tests/Comun/Formularios.cs](tests/ClientesMvc.Tests/Comun/Formularios.cs) | Saca el token antiforgery del HTML y hace el POST con la misma cookie | Nada |
| [tests/ClientesMvc.Tests/ClientesControllerTests.cs](tests/ClientesMvc.Tests/ClientesControllerTests.cs) | Integración: listado, búsqueda, crear válido o inválido, cédula duplicada, sin token, editar, eliminar y 404 | Campos del formulario |
| [tests/ClientesMvc.Tests/ValidacionesTests.cs](tests/ClientesMvc.Tests/ValidacionesTests.cs) | Unitarios de `MayorDeEdad` y del formato de cédula | Casos |

### Cómo viaja un formulario (Post/Redirect/Get)

1. `GET /Clientes/Create`: la vista arma el formulario. `<form asp-action="Create" method="post">` agrega el campo oculto `__RequestVerificationToken`, y la respuesta trae la cookie antiforgery.
2. En el navegador, jQuery Validation lee los atributos `data-val-*` y no deja enviar el formulario con errores obvios. Esos atributos los escriben los Tag Helpers a partir de las DataAnnotations.
3. `POST /Clientes/Create`: `[ValidateAntiForgeryToken]` compara la cookie con el campo y responde 400 si falta alguno. El model binding llena el ViewModel, las DataAnnotations llenan `ModelState` y el controller agrega la regla que necesita la base (cédula única) con `ModelState.AddModelError`.
4. Si `ModelState` no es válido, `return View(vm)` devuelve la misma vista con lo que escribió el usuario y cada mensaje debajo de su campo (`asp-validation-for`).
5. Si es válido, guarda, escribe `TempData["Exito"]` y responde `302` a `/`. El layout muestra el mensaje una sola vez (TempData dura hasta que se lee), y F5 ya no repite el POST.

### Dónde va cada validación

| Regla | Dónde está | En el navegador | En el servidor |
|---|---|---|---|
| Obligatorio, largo máximo, formato de cédula, correo y teléfono | DataAnnotations en `ClienteFormViewModel` | Sí (`data-val-*`) | Sí (`ModelState`) |
| Mayor de 18 años | `[MayorDeEdad]`, un `ValidationAttribute` propio | No: haría falta `IClientModelValidator` y un adaptador de jQuery Validation | Sí |
| Cédula única | `ClientesController.ValidarCedulaUnicaAsync` con `ModelState.AddModelError` | No (con `[Remote]` se podría consultar por AJAX) | Sí |
| Dos usuarios guardan la misma cédula a la vez | Índice único en `AppDbContext` | No | Sí, como excepción de la base |

La cédula se acepta con o sin guiones, se guarda sin guiones (`00112345678`) y se muestra con guiones (`001-1234567-8`). Por eso `001-0000001-7` y `00100000017` cuentan como la misma cédula.

### SQLite o SQL Server

- Por defecto, `"BaseDeDatos": { "Proveedor": "Sqlite" }`. Al arrancar crea `src/ClientesMvc/clientes.db` con 12 clientes de ejemplo (`EnsureCreated` + `DatosSemilla`).
- Con `"Proveedor": "SqlServer"` usa la cadena `SqlServer`, que apunta a LocalDB con la base `ClientesMvc`. `EnsureCreated` la crea con la misma semilla. Esto se probó con LocalDB.
- La búsqueda usa `EF.Functions.Like`. En SQLite no distingue mayúsculas, pero solo en letras sin tilde: `pérez` encuentra a Pérez y `PÉREZ` no. En SQL Server depende del collation: los `_CI_` no distinguen mayúsculas y los `_AS` sí distinguen tildes.

## Diferencias con ASP.NET MVC 5 (.NET Framework)

| Tema | ASP.NET MVC 5 (.NET Framework 4.x) | ASP.NET Core MVC (.NET 8, este proyecto) |
|---|---|---|
| Arranque | `Global.asax` (`Application_Start`) y las clases de `App_Start/` (`RouteConfig`, `FilterConfig`, `BundleConfig`); con OWIN, además `Startup.cs` | `Program.cs`: registra los servicios y arma el pipeline de middlewares en un solo archivo |
| Configuración | `Web.config` (`<appSettings>`, `<connectionStrings>`, `<system.web>`) con transformaciones `Web.Release.config`; se lee con `ConfigurationManager.AppSettings["x"]` | `appsettings.json`, `appsettings.{Entorno}.json` y variables de entorno; se lee con `IConfiguration` o `IOptions<T>` |
| System.Web | Todo depende de `System.Web`: `HttpContext.Current`, `HttpModule`, `HttpHandler`, `Session` | No existe. `HttpContext` llega en el controller o con `IHttpContextAccessor`; los modules y handlers pasan a ser middlewares |
| Paquetes y proyecto | `packages.config` + carpeta `packages/`; `.csproj` largo que lista cada archivo | `<PackageReference>` en un `.csproj` SDK de pocas líneas; los archivos entran solos |
| Vistas | Html helpers: `@Html.TextBoxFor(m => m.Nombre)`, `@Html.ValidationMessageFor(...)`, `@using (Html.BeginForm())` | Tag Helpers: `<input asp-for="Nombre">`, `<span asp-validation-for="Nombre">`, `<form asp-action="Create">` (los Html helpers siguen funcionando) |
| Antiforgery | `@Html.AntiForgeryToken()` a mano en cada form + `[ValidateAntiForgeryToken]` | El `<form method="post">` con Tag Helper agrega el token solo; `[ValidateAntiForgeryToken]` o el filtro global `AutoValidateAntiforgeryTokenAttribute` |
| Bundling | `BundleConfig.cs` con `System.Web.Optimization`; en la vista, `@Scripts.Render("~/bundles/jqueryval")` | No viene: CDN (como aquí), `<script>` a `wwwroot/` con `asp-append-version`, o una herramienta aparte (LibMan, npm + Vite) |
| Inyección de dependencias | No viene integrada: Unity, Autofac o Ninject con `DependencyResolver.SetResolver(...)`. El scaffolding hace `new AppDbContext()` dentro del controller | Integrada: `builder.Services.AddDbContext`/`AddScoped`, inyección por constructor y `@inject` en las vistas |
| Datos | Entity Framework 6: `DbContext` con `base("name=DefaultConnection")` del Web.config; `Enable-Migrations` y `Add-Migration` en la consola del Package Manager | EF Core: `AddDbContext` + `UseSqlServer`/`UseSqlite`, `dotnet ef migrations add`, proveedores para SQLite, SQL Server y PostgreSQL |
| Servidor | IIS o IIS Express, solo en Windows; el pipeline es el de IIS | Kestrel dentro del propio proceso, en Windows, Linux o Docker; IIS es opcional como proxy (ASP.NET Core Module) |
| MVC y Web API | Dos frameworks: `Controller` (System.Web.Mvc) y `ApiController` (System.Web.Http), con filtros y rutas distintos | Uno solo: `Controller` para vistas y `ControllerBase` + `[ApiController]` para APIs |
| Rutas | `routes.MapRoute(...)` en `RouteConfig.cs`; las de atributo con `routes.MapMvcAttributeRoutes()` | `app.MapControllerRoute(...)` y `[Route]` (endpoint routing) |
| Resultados | `ActionResult`, `HttpNotFound()`, `new HttpStatusCodeResult(HttpStatusCode.BadRequest)` | `IActionResult`, `NotFound()`, `BadRequest()` |
| Archivos estáticos | Se sirve cualquier archivo de la carpeta del sitio | Solo `wwwroot/`, y solo con `app.UseStaticFiles()` |
| TempData y Session | TempData se guarda en Session (memoria del servidor) | TempData va en una cookie por defecto; Session hay que activarla con `AddSession()` y `UseSession()` |
| Autenticación | Forms Authentication en Web.config, Membership o Identity 2 sobre OWIN | `AddAuthentication().AddCookie()` o JWT, `[Authorize]` con policies, ASP.NET Core Identity |
| Lenguaje y plataforma | C# 7.3 por defecto; .NET Framework 4.8.x es la última versión y solo recibe parches | C# 12 con .NET 8 LTS, multiplataforma |

No cambia: el patrón MVC, `ModelState`, las DataAnnotations (incluido un `ValidationAttribute` propio), `TempData`, `RedirectToAction`, `[HttpPost]`, `[ValidateAntiForgeryToken]`, Razor (`@model`, `@foreach`, `@section`, layouts y parciales) y jQuery Validation unobtrusive.

El mismo formulario en MVC 5:

```cshtml
@model ClientesMvc.Models.ClienteFormViewModel
@using (Html.BeginForm("Create", "Clientes", FormMethod.Post))
{
    @Html.AntiForgeryToken()
    @Html.ValidationSummary(true, "", new { @class = "text-danger" })
    @Html.LabelFor(m => m.Nombre, new { @class = "form-label" })
    @Html.TextBoxFor(m => m.Nombre, new { @class = "form-control" })
    @Html.ValidationMessageFor(m => m.Nombre, "", new { @class = "text-danger" })
    <button type="submit" class="btn btn-primary">Guardar</button>
}
@section Scripts {
    @Scripts.Render("~/bundles/jqueryval")
}
```

En este proyecto (`Create.cshtml` + `_Formulario.cshtml`):

```cshtml
<form asp-action="Create" method="post">
    <div asp-validation-summary="ModelOnly" class="text-danger"></div>
    <label asp-for="Nombre" class="form-label"></label>
    <input asp-for="Nombre" class="form-control" />
    <span asp-validation-for="Nombre" class="text-danger"></span>
    <button type="submit" class="btn btn-primary">Guardar</button>
</form>
@section Scripts {
    <partial name="_ValidationScriptsPartial" />
}
```

Y el controller que arma el scaffolding de MVC 5:

```csharp
public class ClientesController : Controller
{
    private AppDbContext db = new AppDbContext();   // sin DI: el contexto se crea a mano

    [HttpPost]
    [ValidateAntiForgeryToken]
    public ActionResult Create(ClienteFormViewModel vm)
    {
        if (!ModelState.IsValid)
            return View(vm);

        var cliente = new Cliente();
        vm.CopiarA(cliente);
        db.Clientes.Add(cliente);
        db.SaveChanges();                           // EF6
        TempData["Exito"] = "Cliente creado.";
        return RedirectToAction("Index");
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) db.Dispose();                // en ASP.NET Core lo libera el contenedor de DI
        base.Dispose(disposing);
    }
}
```

Si me toca un sistema viejo:

- Se reconoce por `Global.asax`, `Web.config`, `packages.config`, la carpeta `App_Start/` y la referencia a `System.Web.Mvc` 5.x.
- Se abre con Visual Studio (carga de trabajo ASP.NET y .NET Framework 4.8) y corre en IIS Express. `dotnet build` no lo compila: `error MSB4019: The imported project "...\Microsoft.WebApplication.targets" was not found.` Hay que usar Visual Studio o `msbuild` desde el Developer Command Prompt.
- Para mantenerlo, sigue sus convenciones (Html helpers, EF6, el contenedor que ya use). Para migrarlo, pasa la lógica a bibliotecas `netstandard2.0` que compilen en los dos y mueve pantalla por pantalla a un proyecto ASP.NET Core: YARP manda las rutas que aún no se migraron a la app vieja, y `Microsoft.AspNetCore.SystemWebAdapters` ayuda con el código que usa `HttpContext.Current`.

## Si da error

| Error | Causa | Solución |
|---|---|---|
| Guardar responde `400 Bad Request` y el log (con `"Microsoft.AspNetCore": "Information"`) dice `Antiforgery token validation failed. The required antiforgery request token was not provided in either form field "__RequestVerificationToken" or header value "RequestVerificationToken".` | El formulario no lleva el token: `<form action="...">` escrito a mano, sin `method="post"`, o falta `@addTagHelper` en `_ViewImports.cshtml` | Usa `<form asp-action="Create" method="post">` y revisa `_ViewImports.cshtml` |
| `The required antiforgery cookie ".AspNetCore.Antiforgery.xxxx" is not present.` | POST desde Postman, curl o un test que no pasó antes por el GET del formulario, o que usó otro `HttpClient` | Haz GET al formulario y POST con el mismo cliente y sus cookies (como `Formularios.EnviarAsync`) |
| `InvalidOperationException: The view 'Details' was not found. The following locations were searched: /Views/Clientes/Details.cshtml /Views/Shared/Details.cshtml` | El archivo no se llama como la acción o no está en la carpeta del controller | Renómbralo a `Views/<Controller>/<Accion>.cshtml` o usa `View("Nombre", modelo)` |
| `InvalidOperationException: The model item passed into the ViewDataDictionary is of type 'ClientesMvc.Models.Cliente', but this ViewDataDictionary instance requires a model item of type 'ClientesMvc.Models.ClienteFormViewModel'.` | Mandaste la entidad a una vista que tiene `@model ClienteFormViewModel` | `return View(ClienteFormViewModel.DesdeEntidad(cliente));` |
| `InvalidOperationException: The following sections have been defined but have not been rendered by the page at '/Views/Shared/_Layout.cshtml': 'Scripts'.` | La vista tiene `@section Scripts` y el layout no la dibuja | `@await RenderSectionAsync("Scripts", required: false)` antes de `</body>` |
| `AmbiguousMatchException: The request matched multiple endpoints. Matches: ClientesMvc.Controllers.ClientesController.Delete (ClientesMvc) ClientesMvc.Controllers.ClientesController.DeleteConfirmed (ClientesMvc)` | `DeleteConfirmed` tiene `[ActionName("Delete")]` pero le falta `[HttpPost]` | `[HttpPost, ActionName("Delete")]` |
| `SqliteException: SQLite Error 1: 'no such column: c.Direccion'.` | Agregaste una propiedad a la entidad, y `EnsureCreated` no cambia una base que ya existe | Borra `src/ClientesMvc/clientes.db*`, que se vuelve a crear con la semilla, o usa migraciones |
| `DbUpdateException: An error occurred while saving the entity changes.` con `SQLite Error 19: 'UNIQUE constraint failed: Clientes.Cedula'.` | Se saltó la validación de cédula única, o dos usuarios guardaron la misma cédula a la vez | Llama `ValidarCedulaUnicaAsync` antes de revisar `ModelState.IsValid`; el índice único es la última defensa |
| `SqlException: A network-related or instance-specific error occurred while establishing a connection to SQL Server. ... (provider: SQL Network Interfaces, error: 50 - Local Database Runtime error occurred. The specified LocalDB instance does not exist.` | Proveedor `SqlServer` con una instancia que no existe, o sin LocalDB instalado | `sqllocaldb info` muestra las instancias. Corrige la cadena o vuelve a `"Proveedor": "Sqlite"` |
| El formulario se envía con errores obvios y los mensajes salen solo después del viaje al servidor | Falta `@section Scripts { <partial name="_ValidationScriptsPartial" /> }` en la vista, o el CDN no carga (sin internet, o el `integrity` no coincide con el archivo; la consola F12 lo dice) | Agrega la sección. Si no hay internet, baja los archivos a `wwwroot/lib` y agrega `app.UseStaticFiles()` |

## Cómo lo explico al evaluador

- Separé la entidad `Cliente` del `ClienteFormViewModel`. El formulario solo puede llenar lo que tiene el ViewModel, lo que evita el overposting. Las DataAnnotations validan en el servidor y, con jQuery Validation unobtrusive, también en el navegador.
- Las reglas que necesitan la base, como la cédula única, las valido en el controller y las agrego con `ModelState.AddModelError` al campo, así el mensaje sale junto al input. El índice único de la tabla cubre el caso de dos usuarios a la vez.
- Todos los POST llevan `[ValidateAntiForgeryToken]`, y el Tag Helper del form agrega el token. Siguen el patrón Post/Redirect/Get con un mensaje en TempData, así F5 no duplica un registro.
- Si el sistema de la institución está en MVC 5 sobre .NET Framework, el modelo es el mismo: controllers, Razor y DataAnnotations. Cambian el arranque (Global.asax frente a Program.cs) y la configuración (Web.config). También cambian los Html helpers en lugar de Tag Helpers, EF6, y la DI, que allá hay que agregar con Unity o Autofac.

## Comandos

```bash
dotnet restore
dotnet build
dotnet test                                    # 19 tests: integración (WebApplicationFactory + SQLite en memoria) y unitarios
dotnet run --project src/ClientesMvc           # http://localhost:5170 (crea src/ClientesMvc/clientes.db con 12 clientes)

# SQL Server (LocalDB) sin tocar appsettings.json. En PowerShell: $env:BaseDeDatos__Proveedor="SqlServer"
BaseDeDatos__Proveedor=SqlServer dotnet run --project src/ClientesMvc
sqlcmd -S "(localdb)\MSSQLLocalDB" -Q "DROP DATABASE ClientesMvc"     # para borrarla (con la app detenida)

# Empezar de cero con SQLite (con la app detenida)
rm src/ClientesMvc/clientes.db*

# Paquetes
dotnet add package Microsoft.EntityFrameworkCore.Sqlite --version 8.0.34
dotnet add package Microsoft.EntityFrameworkCore.SqlServer --version 8.0.34
dotnet add package Microsoft.AspNetCore.Mvc.Testing --version 8.0.34       # en el proyecto de tests
```
