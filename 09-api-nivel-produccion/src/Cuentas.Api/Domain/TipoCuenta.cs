namespace Cuentas.Api.Domain;

// OJO: empieza en 1 a propósito. Si el JSON no trae "tipo" llega 0, y [EnumDataType] en el DTO lo rechaza con 400.
public enum TipoCuenta
{
    Ahorro = 1,
    Corriente = 2
}
