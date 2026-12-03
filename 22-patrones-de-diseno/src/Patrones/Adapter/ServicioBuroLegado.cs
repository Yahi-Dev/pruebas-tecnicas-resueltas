// PARA USAR ESTE ARCHIVO
// Qué hace: simula la librería del buró de crédito viejo. Es "de ellos": no se puede cambiar, viene así.
//           Pide la cédula sin guiones y responde un texto con campos separados por "|":
//             CODIGO|CEDULA|PUNTAJE|CATEGORIA|DEUDA_TOTAL|CUENTAS_EN_ATRASO     ej. 00|40212345678|0615|C|380000.50|02
//           CODIGO: 00 = encontrado, 01 = sin historial, 99 = servicio no disponible.
// VA CONECTADO CON: Adapter/BuroCreditoAdapter.cs (el único que la conoce).

namespace Patrones.Adapter;

public class ServicioBuroLegado
{
    private static readonly Dictionary<string, string> Historiales = new()
    {
        ["00112345673"] = "00|00112345673|0702|B|45000.00|00",
        ["40212345678"] = "00|40212345678|0615|C|380000.50|02",
        ["03198765434"] = "00|03198765434|0810|A|0.00|00",
        ["22300456781"] = "00|22300456781|0450|E|98000.00|04",
    };

    // virtual solo para poder simularlo con Moq en los tests.
    public virtual string ConsultarHistorial(string cedulaSinGuiones) =>
        Historiales.TryGetValue(cedulaSinGuiones, out var respuesta) ? respuesta : $"01|{cedulaSinGuiones}";
}
