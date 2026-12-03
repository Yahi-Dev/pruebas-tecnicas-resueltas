// PARA USAR ESTE ARCHIVO
// Qué hace: ayuda a hacer POST a formularios con [ValidateAntiForgeryToken] desde un test: hace GET a la página, saca el
//           token del <input type="hidden" name="__RequestVerificationToken"> y lo agrega a los campos del POST.
// Dónde va: tests/ClientesMvc.Tests/Comun/
// OJO: el token va junto con una cookie que la app manda en el GET. El HttpClient de WebApplicationFactory guarda
//      las cookies solo; usa el MISMO cliente para el GET y el POST o el POST responde 400.

using System.Text.RegularExpressions;

namespace ClientesMvc.Tests.Comun;

public static class Formularios
{
    private static readonly Regex Token = new(
        @"<input[^>]*name=""__RequestVerificationToken""[^>]*value=""([^""]+)""",
        RegexOptions.Compiled);

    public static async Task<string> LeerTokenAsync(HttpClient cliente, string urlFormulario)
    {
        var html = await cliente.GetStringAsync(urlFormulario);
        var coincidencia = Token.Match(html);
        if (!coincidencia.Success)
            throw new InvalidOperationException($"La página {urlFormulario} no tiene token antiforgery (¿falta el Tag Helper del form?).");

        return coincidencia.Groups[1].Value;
    }

    // GET al formulario + POST con los campos y el token, como lo haría el navegador.
    public static async Task<HttpResponseMessage> EnviarAsync(HttpClient cliente, string urlFormulario, string urlPost,
        Dictionary<string, string> campos)
    {
        var token = await LeerTokenAsync(cliente, urlFormulario);
        var datos = new Dictionary<string, string>(campos) { ["__RequestVerificationToken"] = token };
        return await cliente.PostAsync(urlPost, new FormUrlEncodedContent(datos));
    }
}
