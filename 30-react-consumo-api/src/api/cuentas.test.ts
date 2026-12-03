// PARA USAR ESTE ARCHIVO
// Qué hace: tests del módulo de la API con fetch simulado: URL y query string, body del POST, 204 sin cuerpo y
//           la traducción de cada error (0, 400, 409, 429, 500) a ApiError. También que una cancelación no se
//           confunda con un error de red.
// Correr: npm test

import { describe, expect, it, vi } from 'vitest';
import { ApiError, armarQuery, crearCuenta, eliminarCuenta, listarCuentas, obtenerCuenta } from './cuentas';
import { cuentaDeEjemplo, paginaDe, respuestaJson, sinContenido } from '../test/respuestas';

function simularFetch(...respuestas: Response[]) {
  const fetchFalso = vi.fn<typeof fetch>();
  for (const respuesta of respuestas) fetchFalso.mockResolvedValueOnce(respuesta);
  vi.stubGlobal('fetch', fetchFalso);
  return fetchFalso;
}

describe('api/cuentas', () => {
  it('listarCuentas_ConFiltros_ArmaElQueryStringSoloConLosQueTraenValor', async () => {
    // Arrange
    const fetchFalso = simularFetch(respuestaJson(paginaDe([cuentaDeEjemplo()])));

    // Act
    const pagina = await listarCuentas({ pagina: 2, tamanoPagina: 5, titular: '  mar ', tipo: '', activa: false });

    // Assert
    const url = new URL(String(fetchFalso.mock.calls[0][0]));
    expect(url.pathname).toBe('/api/v1/cuentas');
    expect(url.search).toBe('?pagina=2&tamanoPagina=5&titular=mar&activa=false');
    expect(pagina.items[0].titular).toBe('María Fernández');
  });

  it('armarQuery_SinValores_DevuelveTextoVacio', () => {
    // Act
    const query = armarQuery({ titular: '   ', tipo: '' });

    // Assert
    expect(query).toBe('');
  });

  it('crearCuenta_Api201_MandaJsonConContentTypeYDevuelveLaCuenta', async () => {
    // Arrange
    const creada = cuentaDeEjemplo({ id: 13, numeroCuenta: '2000000001', titular: 'Cliente Nuevo' });
    const fetchFalso = simularFetch(respuestaJson(creada, 201));
    const datos = { numeroCuenta: '2000000001', titular: 'Cliente Nuevo', tipo: 'Ahorro' as const, saldoInicial: 1500 };

    // Act
    const resultado = await crearCuenta(datos);

    // Assert
    const [url, opciones] = fetchFalso.mock.calls[0];
    expect(String(url)).toMatch(/\/api\/v1\/cuentas$/);
    expect(opciones?.method).toBe('POST');
    expect(opciones?.headers).toMatchObject({ 'Content-Type': 'application/json' });
    expect(JSON.parse(String(opciones?.body))).toEqual(datos);
    expect(resultado.id).toBe(13);
  });

  it('crearCuenta_Api400_LanzaApiErrorConLosErroresPorCampoEnCamelCase', async () => {
    // Arrange: así responde [ApiController]; "$.saldoInicial" es un error al leer el JSON.
    simularFetch(
      respuestaJson(
        {
          title: 'One or more validation errors occurred.',
          status: 400,
          errors: {
            numeroCuenta: ['El número de cuenta debe tener exactamente 10 dígitos.'],
            Titular: ['El titular debe tener entre 3 y 100 caracteres.'],
            '$.saldoInicial': ['The JSON value could not be converted to System.Decimal.'],
          },
        },
        400,
      ),
    );

    // Act
    const error = await crearCuenta({ numeroCuenta: '123', titular: 'A', tipo: 'Ahorro', saldoInicial: 0 }).catch((e: unknown) => e);

    // Assert
    expect(error).toBeInstanceOf(ApiError);
    const apiError = error as ApiError;
    expect(apiError.status).toBe(400);
    expect(apiError.message).toBe('Hay datos inválidos. Revisa los campos marcados.');
    expect(Object.keys(apiError.errores)).toEqual(['numeroCuenta', 'titular', 'saldoInicial']);
  });

  it('crearCuenta_Api409_UsaElDetailComoMensaje', async () => {
    // Arrange
    simularFetch(
      respuestaJson(
        { title: 'Conflicto con un recurso existente', status: 409, detail: 'Ya existe una cuenta con el número 1000000001.', codigo: 'cuenta.numero_duplicado' },
        409,
      ),
    );

    // Act + Assert
    await expect(crearCuenta({ numeroCuenta: '1000000001', titular: 'Otro', tipo: 'Ahorro', saldoInicial: 0 })).rejects.toMatchObject({
      status: 409,
      message: 'Ya existe una cuenta con el número 1000000001.',
    });
  });

  it('listarCuentas_Api429_DiceCuantosSegundosEsperarConRetryAfter', async () => {
    // Arrange
    simularFetch(respuestaJson({ title: 'Demasiadas peticiones', status: 429 }, 429, { 'Retry-After': '7' }));

    // Act + Assert
    await expect(listarCuentas()).rejects.toMatchObject({ status: 429, message: 'Demasiadas peticiones. Espera 7 s y vuelve a intentar.' });
  });

  it('obtenerCuenta_Api500_MensajeGenericoConElTraceId', async () => {
    // Arrange
    simularFetch(respuestaJson({ title: 'Error interno del servidor', status: 500, traceId: '00-abc-01' }, 500));

    // Act + Assert
    await expect(obtenerCuenta(1)).rejects.toMatchObject({
      status: 500,
      message: 'Ocurrió un error en el servidor. Intenta de nuevo más tarde (traceId 00-abc-01).',
    });
  });

  it('listarCuentas_ApiApagada_LanzaApiErrorConStatus0', async () => {
    // Arrange: así rechaza fetch cuando no hay respuesta (API apagada o CORS bloqueado).
    vi.stubGlobal('fetch', vi.fn<typeof fetch>().mockRejectedValue(new TypeError('Failed to fetch')));

    // Act
    const error = await listarCuentas().catch((e: unknown) => e);

    // Assert
    expect(error).toBeInstanceOf(ApiError);
    expect((error as ApiError).status).toBe(0);
    expect((error as ApiError).message).toMatch(/^No se pudo conectar con la API/);
  });

  it('eliminarCuenta_Api204_TerminaSinLeerElCuerpo', async () => {
    // Arrange
    const fetchFalso = simularFetch(sinContenido());

    // Act
    const resultado = await eliminarCuenta(5);

    // Assert
    expect(resultado).toBeUndefined();
    expect(fetchFalso.mock.calls[0][1]?.method).toBe('DELETE');
    expect(String(fetchFalso.mock.calls[0][0])).toMatch(/\/api\/v1\/cuentas\/5$/);
  });

  it('listarCuentas_Cancelada_RelanzaElAbortErrorSinConvertirloEnApiError', async () => {
    // Arrange: un fetch que solo termina cuando lo cancelan, como el real.
    vi.stubGlobal(
      'fetch',
      vi.fn<typeof fetch>(
        (_url, opciones) =>
          new Promise<Response>((_resolver, rechazar) => {
            opciones?.signal?.addEventListener('abort', () => rechazar(new DOMException('This operation was aborted', 'AbortError')));
          }),
      ),
    );
    const controlador = new AbortController();

    // Act
    const promesa = listarCuentas({}, controlador.signal).catch((e: unknown) => e);
    controlador.abort();
    const error = await promesa;

    // Assert
    expect(error).not.toBeInstanceOf(ApiError);
    expect((error as Error).name).toBe('AbortError');
  });
});
