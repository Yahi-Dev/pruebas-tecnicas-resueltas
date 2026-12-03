// PARA USAR ESTE ARCHIVO
// Qué hace: tests del hook useCuentas con fetch simulado: estados cargando/datos/error, recargar, y que el cleanup
//           cancele la petición vieja (cambio de filtro y desmontaje).
// Correr: npm test

import { act, renderHook, waitFor } from '@testing-library/react';
import { describe, expect, it, vi } from 'vitest';
import type { FiltroCuentas } from '../api/cuentas';
import { cuentaDeEjemplo, paginaDe, respuestaJson } from '../test/respuestas';
import { useCuentas } from './useCuentas';

// fetch que nunca responde: sirve para ver qué pasa con la petición mientras está en camino.
function fetchSinRespuesta() {
  const fetchFalso = vi.fn<typeof fetch>(() => new Promise<Response>(() => {}));
  vi.stubGlobal('fetch', fetchFalso);
  return fetchFalso;
}

describe('useCuentas', () => {
  it('useCuentas_ApiResponde_PasaDeCargandoALosDatos', async () => {
    // Arrange
    vi.stubGlobal('fetch', vi.fn<typeof fetch>().mockResolvedValue(respuestaJson(paginaDe([cuentaDeEjemplo()]))));

    // Act
    const { result } = renderHook(() => useCuentas({ pagina: 1, tamanoPagina: 5 }));

    // Assert
    expect(result.current.cargando).toBe(true);
    await waitFor(() => expect(result.current.cargando).toBe(false));
    expect(result.current.datos?.items).toHaveLength(1);
    expect(result.current.error).toBeNull();
  });

  it('useCuentas_ApiApagada_DevuelveElMensajeDeError', async () => {
    // Arrange
    vi.stubGlobal('fetch', vi.fn<typeof fetch>().mockRejectedValue(new TypeError('Failed to fetch')));

    // Act
    const { result } = renderHook(() => useCuentas({ pagina: 1 }));

    // Assert
    await waitFor(() => expect(result.current.cargando).toBe(false));
    expect(result.current.error).toMatch(/^No se pudo conectar con la API/);
    expect(result.current.datos).toBeNull();
  });

  it('useCuentas_CambiaElFiltroAntesDeLaRespuesta_CancelaLaPeticionAnterior', () => {
    // Arrange
    const fetchFalso = fetchSinRespuesta();
    const { rerender, unmount } = renderHook((filtro: FiltroCuentas) => useCuentas(filtro), { initialProps: { pagina: 1 } });

    // Act
    rerender({ pagina: 2 });

    // Assert: la primera quedó cancelada; la segunda se cancela al desmontar.
    const primera = fetchFalso.mock.calls[0][1]?.signal;
    const segunda = fetchFalso.mock.calls[1][1]?.signal;
    expect(primera?.aborted).toBe(true);
    expect(segunda?.aborted).toBe(false);
    unmount();
    expect(segunda?.aborted).toBe(true);
  });

  it('useCuentas_MismoFiltroEnUnObjetoNuevo_NoVuelveAPedir', () => {
    // Arrange
    const fetchFalso = fetchSinRespuesta();
    const { rerender } = renderHook((filtro: FiltroCuentas) => useCuentas(filtro), { initialProps: { pagina: 1, titular: 'mar' } });

    // Act: mismo contenido, otro objeto (lo que pasa en cada render del padre).
    rerender({ pagina: 1, titular: 'mar' });

    // Assert
    expect(fetchFalso).toHaveBeenCalledTimes(1);
  });

  it('recargar_DespuesDeCargar_VuelveAPedirLaMismaPagina', async () => {
    // Arrange
    const fetchFalso = vi
      .fn<typeof fetch>()
      .mockResolvedValueOnce(respuestaJson(paginaDe([cuentaDeEjemplo()])))
      .mockResolvedValueOnce(respuestaJson(paginaDe([])));
    vi.stubGlobal('fetch', fetchFalso);
    const { result } = renderHook(() => useCuentas({ pagina: 1 }));
    await waitFor(() => expect(result.current.cargando).toBe(false));

    // Act
    act(() => result.current.recargar());

    // Assert
    expect(result.current.cargando).toBe(true);
    await waitFor(() => expect(result.current.datos?.items).toHaveLength(0));
    expect(fetchFalso).toHaveBeenCalledTimes(2);
    expect(fetchFalso.mock.calls[1][0]).toBe(fetchFalso.mock.calls[0][0]);
  });
});
