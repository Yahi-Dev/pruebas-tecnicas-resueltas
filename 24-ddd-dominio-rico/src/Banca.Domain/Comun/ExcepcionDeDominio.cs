// PARA USAR ESTE ARCHIVO
// Qué hace: la base de todas las reglas del dominio que se rompen. ManejadorErrores la convierte en 422 sin conocer
//           cada una, y manda el Codigo para que el front sepa cuál fue sin leer el mensaje.
// Dónde va: Domain/Comun/
// Cuándo crear una clase propia: cuando alguien la va a atrapar o distinguir (SaldoInsuficienteException). Para una
//           validación simple alcanza con esta: throw new ExcepcionDeDominio("El titular es obligatorio.");

namespace Banca.Domain.Comun;

public class ExcepcionDeDominio(string mensaje, string codigo = "regla-de-negocio") : Exception(mensaje)
{
    public string Codigo { get; } = codigo;
}

// La lanza Dinero al sumar, restar o comparar monedas distintas, y Cuenta si la operación no es en su moneda.
public sealed class MonedaDistintaException(Moneda esperada, Moneda recibida)
    : ExcepcionDeDominio($"No se pueden mezclar monedas: se esperaba {esperada} y llegó {recibida}.", "moneda-distinta");
