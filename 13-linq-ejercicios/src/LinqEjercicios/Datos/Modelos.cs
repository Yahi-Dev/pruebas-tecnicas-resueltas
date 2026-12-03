// PARA USAR ESTE ARCHIVO
// Qué hace: las clases de los ejercicios (records inmutables): Cliente, Cuenta y Transaccion.
// Dónde va: Datos/
// Depende de: nada.
// VA CONECTADO CON: DatosDePrueba.cs, que crea las listas en memoria.

namespace LinqEjercicios.Datos;

public enum TipoCuenta { Ahorro, Corriente }

public enum EstadoCuenta { Activa, Inactiva, Cerrada }

public enum TipoTransaccion { Deposito, Retiro, TransferenciaEnviada, TransferenciaRecibida }

public record Cliente(int Id, string Cedula, string Nombre, string? Email, string Provincia, DateOnly FechaRegistro);

public record Cuenta(int Id, string Numero, int ClienteId, TipoCuenta Tipo, string Moneda, decimal Saldo, EstadoCuenta Estado);

public record Transaccion(int Id, int CuentaId, TipoTransaccion Tipo, decimal Monto, DateTime Fecha, string Descripcion)
{
    // Positivo si entra dinero, negativo si sale. Lo usan los ejercicios de saldo acumulado.
    public decimal MontoConSigno =>
        Tipo is TipoTransaccion.Deposito or TipoTransaccion.TransferenciaRecibida ? Monto : -Monto;
}
