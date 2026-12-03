// PARA USAR ESTE ARCHIVO
// Qué hace: value object para el dinero: un monto SIEMPRE con su moneda. Es inmutable (sumar devuelve otro Dinero)
//           y se compara por valor: Dinero.De(100, DOP) == Dinero.De(100.00m, DOP) aunque sean dos instancias.
// Dónde va: Domain/Comun/ (lo usa todo el dominio).
// Por qué no un decimal suelto: con un decimal nada impide sumar pesos con dólares ni guardar 10.555. Aquí las dos
//           cosas lanzan excepción, y la regla está en un solo lugar.
// Cómo se guarda: EF Core 8 con ComplexProperty, como columnas de la tabla del dueño (Api/Datos/Configuraciones.cs).

using System.Globalization;

namespace Banca.Domain.Comun;

public sealed record Dinero
{
    // Privado: se crea con De(...) o Cero(...), que validan. EF Core también lo usa al leer de la base.
    private Dinero(decimal monto, Moneda moneda)
    {
        Monto = monto;
        Moneda = moneda;
    }

    // Sin setter: nadie puede cambiar un Dinero. Para otro valor, se crea otro Dinero.
    public decimal Monto { get; }
    public Moneda Moneda { get; }

    public bool EsPositivo => Monto > 0;

    public static Dinero De(decimal monto, Moneda moneda)
    {
        if (!Enum.IsDefined(moneda))
            throw new ExcepcionDeDominio($"La moneda {(int)moneda} no existe.");
        if (decimal.Round(monto, 2) != monto)
            throw new ExcepcionDeDominio(string.Create(CultureInfo.InvariantCulture, $"El monto {monto} tiene más de 2 decimales."));

        return new Dinero(monto, moneda);
    }

    public static Dinero Cero(Moneda moneda) => De(0m, moneda);

    // Devuelven un Dinero NUEVO: el original queda igual.
    public Dinero Sumar(Dinero otro) => new(Monto + MismaMoneda(otro).Monto, Moneda);

    public Dinero Restar(Dinero otro) => new(Monto - MismaMoneda(otro).Monto, Moneda);

    public static Dinero operator +(Dinero a, Dinero b) => a.Sumar(b);

    public static Dinero operator -(Dinero a, Dinero b) => a.Restar(b);

    public static bool operator <(Dinero a, Dinero b) => a.Monto < a.MismaMoneda(b).Monto;

    public static bool operator >(Dinero a, Dinero b) => a.Monto > a.MismaMoneda(b).Monto;

    public override string ToString() => string.Create(CultureInfo.InvariantCulture, $"{Moneda} {Monto:N2}");

    // OJO: mezclar monedas es un error de lógica, no algo que se convierta solo. Para cambiar de moneda hace falta una
    //      tasa, y eso es otra operación (Convertir) con su propia regla.
    private Dinero MismaMoneda(Dinero otro) =>
        otro.Moneda == Moneda ? otro : throw new MonedaDistintaException(Moneda, otro.Moneda);
}
