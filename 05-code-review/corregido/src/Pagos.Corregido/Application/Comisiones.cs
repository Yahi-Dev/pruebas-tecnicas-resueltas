using Pagos.Corregido.Domain;

namespace Pagos.Corregido.Application;

// PARA USAR ESTE ARCHIVO
// Qué hace: comisión por marca de tarjeta SIN switch (OCP): cada marca es una clase y la calculadora elige por TipoTarjeta.
// Dónde va: Application/
// Depende de: TipoTarjeta.
// Registrar: builder.Services.AddSingleton<IComisionTarjeta, ComisionVisa>(); (una línea por marca) y AddSingleton<CalculadoraComision>();
public interface IComisionTarjeta
{
    TipoTarjeta Tipo { get; }

    decimal Calcular(decimal monto);
}

// CAMBIA AQUÍ: porcentajes del contrato con cada marca. Marca nueva = clase nueva + una línea en AddPagos; PagoService no se toca.
public sealed class ComisionVisa : IComisionTarjeta
{
    public TipoTarjeta Tipo => TipoTarjeta.Visa;

    public decimal Calcular(decimal monto) => monto * 0.025m;
}

public sealed class ComisionMastercard : IComisionTarjeta
{
    public TipoTarjeta Tipo => TipoTarjeta.Mastercard;

    public decimal Calcular(decimal monto) => monto * 0.028m;
}

public sealed class ComisionAmex : IComisionTarjeta
{
    public TipoTarjeta Tipo => TipoTarjeta.Amex;

    public decimal Calcular(decimal monto) => monto * 0.035m;
}

public sealed class CalculadoraComision
{
    private readonly Dictionary<TipoTarjeta, IComisionTarjeta> _porTipo;

    public CalculadoraComision(IEnumerable<IComisionTarjeta> comisiones)
    {
        // OJO: si registras dos clases para la misma marca, sale "An item with the same key has already been added".
        _porTipo = comisiones.ToDictionary(c => c.Tipo);
    }

    public decimal Calcular(TipoTarjeta tipo, decimal monto)
    {
        if (!_porTipo.TryGetValue(tipo, out var comision))
            throw new InvalidOperationException($"No hay comisión registrada para {tipo}. Registra su IComisionTarjeta en AddPagos.");

        // OJO: redondeo explícito a centavos. Math.Round sin MidpointRounding usa redondeo bancario (ToEven).
        return Math.Round(comision.Calcular(monto), 2, MidpointRounding.AwayFromZero);
    }
}
