// PARA USAR ESTE ARCHIVO
// Qué hace: fake de la lista de sanciones: responde según un HashSet en memoria, cuenta las consultas y puede
//           simular que el servicio está caído.
// Dónde va: proyecto de tests, Ayudas/
// Uso: en ApiFactory: services.AddSingleton<IListaSancionesClient>(ListaSanciones);
// OJO: fake vs mock: un fake es una clase escrita a mano que funciona de verdad (aquí con un HashSet); un mock (Moq)
//      se configura en cada test con Setup/Verify. El fake conviene cuando lo usan muchos tests o cuando va metido
//      en el contenedor de DI de la API, como en los tests de integración.

using Transferencias.Api.Application;

namespace Transferencias.Tests.Ayudas;

public class ListaSancionesFalsa : IListaSancionesClient
{
    public HashSet<string> NombresEnLista { get; } = new(StringComparer.OrdinalIgnoreCase);
    public bool SimularCaida { get; set; }
    public int Consultas { get; private set; }

    public Task<bool> EstaEnListaAsync(string nombre, CancellationToken ct = default)
    {
        Consultas++;
        if (SimularCaida)
            throw new HttpRequestException("No se pudo conectar con la lista de sanciones (simulado).");

        return Task.FromResult(NombresEnLista.Contains(nombre));
    }

    public void Reiniciar()
    {
        NombresEnLista.Clear();
        SimularCaida = false;
        Consultas = 0;
    }
}
