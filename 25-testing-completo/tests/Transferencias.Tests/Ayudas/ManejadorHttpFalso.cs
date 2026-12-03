// PARA USAR ESTE ARCHIVO
// Qué hace: HttpMessageHandler falso: devuelve la respuesta que le des y guarda la última petición para revisarla.
// Dónde va: proyecto de tests, Ayudas/
// Uso: var http = new HttpClient(new ManejadorHttpFalso(HttpStatusCode.OK, json)) { BaseAddress = new Uri("http://sanciones.test/") };
// OJO: así se prueba una clase que usa HttpClient sin red y sin mockear HttpClient (GetAsync y compañía no son virtuales).

using System.Net;
using System.Text;

namespace Transferencias.Tests.Ayudas;

public class ManejadorHttpFalso(HttpStatusCode status, string json) : HttpMessageHandler
{
    public HttpRequestMessage? UltimaPeticion { get; private set; }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        UltimaPeticion = request;
        return Task.FromResult(new HttpResponseMessage(status)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json")
        });
    }
}
