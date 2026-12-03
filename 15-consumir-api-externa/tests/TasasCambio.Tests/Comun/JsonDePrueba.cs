namespace TasasCambio.Tests.Comun;

// Respuestas con el formato real de https://open.er-api.com/v6/latest/USD (recortadas).
public static class JsonDePrueba
{
    public const string TasasUsd = """
        {
          "result": "success",
          "provider": "https://www.exchangerate-api.com",
          "time_last_update_unix": 1796256151,
          "time_last_update_utc": "Thu, 03 Dec 2026 00:02:31 +0000",
          "base_code": "USD",
          "rates": { "USD": 1, "DOP": 60.5, "EUR": 0.921906 }
        }
        """;

    // OJO: la API real responde así con HTTP 200 cuando la moneda no existe.
    public const string MonedaNoSoportada = """{"result":"error","error-type":"unsupported-code"}""";

    public const string Invalido = "<html>esto no es JSON</html>";
}
