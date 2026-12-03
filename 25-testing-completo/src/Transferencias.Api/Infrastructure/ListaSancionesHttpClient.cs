// PARA USAR ESTE ARCHIVO
// Qué hace: cliente HTTP del servicio externo de lista de sanciones: GET api/sanciones?nombre=... -> { "nombre", "enLista" }.
// Dónde va: Infrastructure/
// Registrar: builder.Services.AddHttpClient<IListaSancionesClient, ListaSancionesHttpClient>(c => c.BaseAddress = ...);
// OJO: HttpClient no se mockea con Moq (GetAsync no es virtual). Para probar esta clase se le pasa un
//      HttpMessageHandler falso: ver tests/.../Unitarios/ListaSancionesHttpClientTests.cs.

using System.Net.Http.Json;
using Transferencias.Api.Application;

namespace Transferencias.Api.Infrastructure;

public class ListaSancionesHttpClient(HttpClient http) : IListaSancionesClient
{
    public async Task<bool> EstaEnListaAsync(string nombre, CancellationToken ct = default)
    {
        // GetFromJsonAsync lanza HttpRequestException si la respuesta no es 2xx.
        var respuesta = await http.GetFromJsonAsync<RespuestaListaSanciones>(
            $"api/sanciones?nombre={Uri.EscapeDataString(nombre)}", ct);

        return respuesta?.EnLista ?? throw new HttpRequestException("La lista de sanciones respondió sin datos.");
    }

    private sealed record RespuestaListaSanciones(string Nombre, bool EnLista);
}
