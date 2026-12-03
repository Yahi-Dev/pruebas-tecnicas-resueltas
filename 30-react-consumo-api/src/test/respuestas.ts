// PARA USAR ESTE ARCHIVO
// Qué hace: datos y respuestas HTTP de ejemplo para simular la API en los tests (sin levantar la API real).
// Uso: vi.stubGlobal('fetch', vi.fn<typeof fetch>().mockResolvedValue(respuestaJson(paginaDe([cuentaDeEjemplo()]))));
// OJO: un Response solo se puede leer una vez; para varias llamadas usa mockResolvedValueOnce con uno nuevo cada vez.

import type { Cuenta, PaginaResultado } from '../api/cuentas';

export function cuentaDeEjemplo(cambios: Partial<Cuenta> = {}): Cuenta {
  return {
    id: 1,
    numeroCuenta: '1000000001',
    titular: 'María Fernández',
    tipo: 'Ahorro',
    saldo: 25000,
    activa: true,
    fechaCreacion: '2026-12-03T12:37:44.28',
    ...cambios,
  };
}

export function paginaDe(items: Cuenta[], pagina = 1, tamanoPagina = 5, totalRegistros = items.length): PaginaResultado<Cuenta> {
  return { items, pagina, tamanoPagina, totalRegistros, totalPaginas: Math.ceil(totalRegistros / tamanoPagina) };
}

// Igual que la API: JSON normal en 2xx y application/problem+json en los errores.
export function respuestaJson(cuerpo: unknown, status = 200, encabezados: Record<string, string> = {}): Response {
  const tipo = status >= 400 ? 'application/problem+json; charset=utf-8' : 'application/json; charset=utf-8';
  return new Response(JSON.stringify(cuerpo), { status, headers: { 'Content-Type': tipo, ...encabezados } });
}

export function sinContenido(): Response {
  return new Response(null, { status: 204 });
}
