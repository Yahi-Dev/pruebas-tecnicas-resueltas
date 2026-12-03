// PARA USAR ESTE ARCHIVO
// Qué hace: los domain events de Cuenta. Cuenta los registra cuando cambia; BancaDbContext los publica después de
//           guardar y los manejadores (Api/Eventos/) reaccionan: alertas, avisos al cliente.
// Por qué llevan el número y no el Id: una cuenta nueva no tiene Id hasta que se guarda, y el evento nace antes.

using Banca.Domain.Comun;

namespace Banca.Domain.Cuentas;

public sealed record CuentaAbierta(string Numero, string Titular, Moneda Moneda, DateTime OcurrioEl) : IEventoDeDominio;

public sealed record DineroDepositado(string Numero, Dinero Monto, Dinero SaldoNuevo, DateTime OcurrioEl) : IEventoDeDominio;

public sealed record DineroRetirado(string Numero, Dinero Monto, Dinero SaldoNuevo, DateTime OcurrioEl) : IEventoDeDominio;

public sealed record TransferenciaRealizada(string Origen, string Destino, Dinero Monto, DateTime OcurrioEl) : IEventoDeDominio;

public sealed record CuentaBloqueada(string Numero, string Motivo, DateTime OcurrioEl) : IEventoDeDominio;
