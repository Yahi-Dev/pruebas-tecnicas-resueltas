// PARA USAR ESTE ARCHIVO
// Qué hace: SINGLETON. La tasa del dólar del día: se carga una vez (al arrancar o con un proceso programado) y la leen
//           todas las peticiones. Tiene que haber UNA sola instancia para toda la aplicación: eso lo da AddSingleton.
// Dónde va: Singleton/ (en una API, Infrastructure/)
// Registrar: services.AddSingleton<TasaDeCambio>();
// OJO: con AddScoped cada petición tendría su propia copia, vacía: la tasa que carga el proceso no la vería nadie.
// VA CONECTADO CON: Observer/Observadores.cs (AlertaTransaccionGrande la usa para pasar pesos a dólares).

namespace Patrones.Singleton;

public sealed record Cotizacion(decimal PesosPorDolar, DateOnly Fecha);

public class TasaDeCambio
{
    // OJO: la leen muchos hilos a la vez. Un decimal ocupa 16 bytes y no se escribe de un solo golpe: otro hilo podría
    //      leer media tasa vieja y media nueva. Por eso va dentro de un record inmutable y se cambia la referencia
    //      completa (eso sí es atómico); volatile hace que todos los hilos vean el cambio enseguida.
    private volatile Cotizacion? _actual;

    public Cotizacion Actual => _actual
        ?? throw new InvalidOperationException("La tasa de cambio no se ha cargado todavía. Llama a Actualizar(...) al arrancar la aplicación.");

    public void Actualizar(decimal pesosPorDolar, DateOnly fecha)
    {
        if (pesosPorDolar <= 0)
            throw new ArgumentOutOfRangeException(nameof(pesosPorDolar), "La tasa tiene que ser mayor que cero.");

        _actual = new Cotizacion(pesosPorDolar, fecha);
    }

    public decimal ADolares(decimal pesos) => Math.Round(pesos / Actual.PesosPorDolar, 2);
}
