// PARA USAR ESTE ARCHIVO
// Qué hace: contrato del servicio externo (HTTP) que dice si una persona está en la lista de sanciones.
// Dónde va: Application/ (la implementación con HttpClient está en Infrastructure/ListaSancionesHttpClient.cs).
// Registrar: builder.Services.AddHttpClient<IListaSancionesClient, ListaSancionesHttpClient>(...); en Program.cs
// OJO: lo externo SÍ se mockea: en unitarios con Moq y en integración con un fake (tests/.../Ayudas/ListaSancionesFalsa.cs).

namespace Transferencias.Api.Application;

public interface IListaSancionesClient
{
    // true si el nombre aparece en la lista. Lanza HttpRequestException si el servicio no responde bien.
    Task<bool> EstaEnListaAsync(string nombre, CancellationToken ct = default);
}
