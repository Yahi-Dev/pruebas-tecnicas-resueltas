// PARA USAR ESTE ARCHIVO
// Qué hace: todas las llamadas a la API de cuentas (proyecto 09) con fetch, los tipos iguales a sus DTO y la
//           traducción de los errores (ProblemDetails) a un ApiError con mensaje claro y errores por campo.
// Dónde va: src/api/ (un archivo por recurso de la API).
// Depende de: VITE_API_URL en .env (ver .env.example); si no está, usa http://localhost:5090.
// Uso: const pagina = await listarCuentas({ pagina: 1, titular: 'mar' }, controlador.signal);
// VA CONECTADO CON: hooks/useCuentas.ts (listado) y components/FormularioCuenta.tsx (crear y editar).

// PASO 1: URL base. CAMBIA AQUÍ el valor por defecto, o pon VITE_API_URL en .env y reinicia `npm run dev`.
// OJO: Vite solo expone al navegador las variables que empiezan con VITE_, y las lee al arrancar.
export const API_URL = import.meta.env.VITE_API_URL ?? 'http://localhost:5090';
const RECURSO = `${API_URL}/api/v1/cuentas`;

// PASO 2: tipos iguales a los DTO de la API (CuentaDtos.cs y PaginaResultado.cs). Los enums llegan como texto.
export type TipoCuenta = 'Ahorro' | 'Corriente';

export interface Cuenta {
  id: number;
  numeroCuenta: string;
  titular: string;
  tipo: TipoCuenta;
  saldo: number;
  activa: boolean;
  fechaCreacion: string; // texto ISO, por ejemplo "2026-12-03T12:37:44.28"
}

export interface PaginaResultado<T> {
  items: T[];
  pagina: number;
  tamanoPagina: number;
  totalRegistros: number;
  totalPaginas: number;
}

// Body del POST.
export interface CrearCuenta {
  numeroCuenta: string;
  titular: string;
  tipo: TipoCuenta;
  saldoInicial: number;
}

// Body del PUT (el número de cuenta y el saldo no se editan).
export interface ActualizarCuenta {
  titular: string;
  tipo: TipoCuenta;
  activa: boolean;
}

// Query string del GET; lo que no venga (o venga vacío) no se manda.
export interface FiltroCuentas {
  pagina?: number;
  tamanoPagina?: number;
  titular?: string;
  tipo?: TipoCuenta | '';
  activa?: boolean;
}

// Formato de error de la API (RFC 7807). `errors` solo viene en el 400 de validación; `codigo` en 404 y 409.
export interface ProblemDetails {
  type?: string;
  title?: string;
  status?: number;
  detail?: string;
  instance?: string;
  traceId?: string;
  codigo?: string;
  errors?: Record<string, string[]>;
}

// OJO: campos declarados aparte y no `constructor(public status...)`: el tsconfig de Vite trae
//      erasableSyntaxOnly y ese atajo de TypeScript no compila.
export class ApiError extends Error {
  readonly status: number; // 0 = no hubo respuesta (API apagada, URL mal escrita o CORS)
  readonly errores: Record<string, string[]>; // por campo, con la clave en camelCase como el JSON
  readonly problema?: ProblemDetails;

  constructor(status: number, mensaje: string, problema?: ProblemDetails) {
    super(mensaje);
    this.name = 'ApiError';
    this.status = status;
    this.problema = problema;
    this.errores = normalizarErrores(problema?.errors);
  }
}

// PASO 3: las 5 operaciones. `signal` permite cancelar la petición (AbortController).
export function listarCuentas(filtro: FiltroCuentas = {}, signal?: AbortSignal) {
  return pedir<PaginaResultado<Cuenta>>(`${RECURSO}${armarQuery(filtro)}`, { signal });
}

export function obtenerCuenta(id: number, signal?: AbortSignal) {
  return pedir<Cuenta>(`${RECURSO}/${id}`, { signal });
}

export function crearCuenta(datos: CrearCuenta) {
  return pedir<Cuenta>(RECURSO, { method: 'POST', body: JSON.stringify(datos) }); // 201 con la cuenta creada
}

export function actualizarCuenta(id: number, datos: ActualizarCuenta) {
  return pedir<void>(`${RECURSO}/${id}`, { method: 'PUT', body: JSON.stringify(datos) }); // 204 sin cuerpo
}

export function eliminarCuenta(id: number) {
  return pedir<void>(`${RECURSO}/${id}`, { method: 'DELETE' }); // 204 sin cuerpo
}

// Texto para mostrar de cualquier error (ApiError o lo que sea que se lanzó).
export function mensajeDeError(error: unknown): string {
  if (error instanceof ApiError) return error.message;
  return 'Ocurrió un error inesperado. Intenta de nuevo.';
}

// ?pagina=1&tamanoPagina=5&titular=mar&tipo=Ahorro&activa=true (solo lo que trae valor).
export function armarQuery(filtro: FiltroCuentas): string {
  const parametros = new URLSearchParams();
  if (filtro.pagina) parametros.set('pagina', String(filtro.pagina));
  if (filtro.tamanoPagina) parametros.set('tamanoPagina', String(filtro.tamanoPagina));
  if (filtro.titular?.trim()) parametros.set('titular', filtro.titular.trim());
  if (filtro.tipo) parametros.set('tipo', filtro.tipo);
  if (filtro.activa !== undefined) parametros.set('activa', String(filtro.activa));
  const texto = parametros.toString();
  return texto ? `?${texto}` : '';
}

// PASO 4: un solo lugar que llama a fetch y convierte cualquier falla en ApiError.
async function pedir<T>(url: string, opciones: RequestInit = {}): Promise<T> {
  let respuesta: Response;
  try {
    respuesta = await fetch(url, {
      ...opciones,
      // Content-Type solo cuando hay body (POST y PUT); sin él, la API responde 415.
      headers: opciones.body ? { Accept: 'application/json', 'Content-Type': 'application/json' } : { Accept: 'application/json' },
    });
  } catch (error) {
    // Cancelada a propósito (cambió el filtro o se desmontó el componente): se relanza tal cual.
    if (opciones.signal?.aborted) throw error;
    // OJO: fetch solo falla aquí cuando NO hubo respuesta. Un 400 o un 500 no entran a este catch.
    throw new ApiError(0, `No se pudo conectar con la API (${API_URL}). Revisa que esté corriendo y que CORS permita este origen.`);
  }

  if (!respuesta.ok) throw await crearError(respuesta);

  // SIN ESTO NO FUNCIONA: el 204 de PUT y DELETE no trae cuerpo y respuesta.json() fallaría.
  if (respuesta.status === 204) return undefined as T;
  return (await respuesta.json()) as T;
}

async function crearError(respuesta: Response): Promise<ApiError> {
  let problema: ProblemDetails | undefined;
  // La API responde application/problem+json; un proxy o un 502 pueden venir sin cuerpo o en HTML.
  if (respuesta.headers.get('Content-Type')?.includes('json')) {
    try {
      problema = (await respuesta.json()) as ProblemDetails;
    } catch {
      problema = undefined;
    }
  }
  return new ApiError(respuesta.status, mensajePara(respuesta, problema), problema);
}

function mensajePara(respuesta: Response, problema?: ProblemDetails): string {
  switch (respuesta.status) {
    case 400:
      return 'Hay datos inválidos. Revisa los campos marcados.';
    case 404:
      return problema?.detail ?? 'La cuenta no existe o ya fue eliminada.';
    case 409:
      return problema?.detail ?? 'Ya existe una cuenta con esos datos.';
    case 429: {
      // Retry-After se puede leer porque la API lo expone en CORS (WithExposedHeaders).
      const segundos = respuesta.headers.get('Retry-After');
      return segundos
        ? `Demasiadas peticiones. Espera ${segundos} s y vuelve a intentar.`
        : 'Demasiadas peticiones. Espera unos segundos y vuelve a intentar.';
    }
    default:
      if (respuesta.status >= 500) {
        const traza = problema?.traceId ? ` (traceId ${problema.traceId})` : '';
        return `Ocurrió un error en el servidor. Intenta de nuevo más tarde${traza}.`;
      }
      return problema?.detail ?? problema?.title ?? `La API respondió ${respuesta.status}.`;
  }
}

// "NumeroCuenta" o "$.saldoInicial" (error al leer el JSON) quedan como "numeroCuenta" y "saldoInicial".
function normalizarErrores(errores?: Record<string, string[]>): Record<string, string[]> {
  const resultado: Record<string, string[]> = {};
  for (const [clave, mensajes] of Object.entries(errores ?? {})) {
    const campo = clave.replace(/^\$\./, '');
    const camel = campo.charAt(0).toLowerCase() + campo.slice(1);
    resultado[camel] = [...(resultado[camel] ?? []), ...mensajes];
  }
  return resultado;
}
