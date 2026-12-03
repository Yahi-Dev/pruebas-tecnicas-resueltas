using Microsoft.AspNetCore.Mvc;

namespace ClientesMvc.Controllers;

// Solo la página de error de producción: app.UseExceptionHandler("/Home/Error") en Program.cs -> Views/Shared/Error.cshtml.
public class HomeController : Controller
{
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() => View();
}
