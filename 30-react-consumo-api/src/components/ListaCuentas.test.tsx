// PARA USAR ESTE ARCHIVO
// Qué hace: tests de la lista con fetch simulado: filas y paginación, mensaje de error con Reintentar, filtros,
//           y Eliminar con y sin confirmación.
// Correr: npm test

import { render, screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { describe, expect, it, vi } from 'vitest';
import type { FiltroCuentas } from '../api/cuentas';
import { cuentaDeEjemplo, paginaDe, respuestaJson, sinContenido } from '../test/respuestas';
import { ListaCuentas } from './ListaCuentas';

const maria = cuentaDeEjemplo();
const jose = cuentaDeEjemplo({ id: 2, numeroCuenta: '1000000002', titular: 'José Martínez', tipo: 'Corriente', saldo: 8500.5, activa: false });

function simularFetch(...respuestas: Array<Response | Error>) {
  const fetchFalso = vi.fn<typeof fetch>();
  for (const respuesta of respuestas) {
    if (respuesta instanceof Error) fetchFalso.mockRejectedValueOnce(respuesta);
    else fetchFalso.mockResolvedValueOnce(respuesta);
  }
  vi.stubGlobal('fetch', fetchFalso);
  return fetchFalso;
}

function renderizarLista(filtro: FiltroCuentas = { pagina: 1, tamanoPagina: 5 }) {
  const props = { filtro, onCambiarFiltro: vi.fn(), onEditar: vi.fn(), onAviso: vi.fn() };
  render(<ListaCuentas {...props} />);
  return props;
}

describe('ListaCuentas', () => {
  it('ListaCuentas_ApiDevuelvePagina_MuestraLasFilasYLaPaginacion', async () => {
    // Arrange: 12 cuentas en total, 5 por página.
    simularFetch(respuestaJson(paginaDe([maria, jose], 1, 5, 12)));

    // Act
    renderizarLista();

    // Assert
    expect(screen.getByText('Cargando cuentas...')).toBeInTheDocument();
    expect(await screen.findByText('María Fernández')).toBeInTheDocument();
    expect(screen.getByText('José Martínez')).toBeInTheDocument();
    expect(screen.getByText('Inactiva')).toBeInTheDocument();
    expect(screen.getByText('Página 1 de 3 (12 cuentas)')).toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'Anterior' })).toBeDisabled();
    expect(screen.queryByText('Cargando cuentas...')).not.toBeInTheDocument();
  });

  it('ListaCuentas_ApiApagada_MuestraElErrorYReintentarVuelveAPedir', async () => {
    // Arrange
    const fetchFalso = simularFetch(new TypeError('Failed to fetch'), respuestaJson(paginaDe([maria])));
    renderizarLista();

    // Act
    const alerta = await screen.findByRole('alert');
    await userEvent.click(screen.getByRole('button', { name: 'Reintentar' }));

    // Assert
    expect(alerta).toHaveTextContent('No se pudo conectar con la API');
    expect(await screen.findByText('María Fernández')).toBeInTheDocument();
    expect(fetchFalso).toHaveBeenCalledTimes(2);
  });

  it('ListaCuentas_ApiSinResultados_MuestraMensajeDeVacio', async () => {
    // Arrange
    simularFetch(respuestaJson(paginaDe([], 1, 5, 0)));

    // Act
    renderizarLista({ pagina: 1, tamanoPagina: 5, titular: 'zzz' });

    // Assert
    expect(await screen.findByText('No hay cuentas con esos filtros.')).toBeInTheDocument();
    expect(screen.queryByRole('table')).not.toBeInTheDocument();
  });

  it('Siguiente_EnLaPrimeraPagina_PideLaPagina2', async () => {
    // Arrange
    simularFetch(respuestaJson(paginaDe([maria, jose], 1, 5, 12)));
    const props = renderizarLista();
    await screen.findByText('María Fernández');

    // Act
    await userEvent.click(screen.getByRole('button', { name: 'Siguiente' }));

    // Assert
    expect(props.onCambiarFiltro).toHaveBeenCalledWith({ pagina: 2, tamanoPagina: 5 });
  });

  it('Buscar_ConFiltros_VuelveALaPagina1ConTitularTipoYEstado', async () => {
    // Arrange
    simularFetch(respuestaJson(paginaDe([maria], 3, 5, 12)));
    const props = renderizarLista({ pagina: 3, tamanoPagina: 5 });

    // Act
    await userEvent.type(screen.getByLabelText('Titular'), 'mar');
    await userEvent.selectOptions(screen.getByLabelText('Tipo'), 'Ahorro');
    await userEvent.selectOptions(screen.getByLabelText('Estado'), 'false');
    await userEvent.click(screen.getByRole('button', { name: 'Buscar' }));

    // Assert
    expect(props.onCambiarFiltro).toHaveBeenCalledWith({ pagina: 1, tamanoPagina: 5, titular: 'mar', tipo: 'Ahorro', activa: false });
  });

  it('Eliminar_ConfirmaYApi204_LlamaDeleteAvisaYRecarga', async () => {
    // Arrange: página con 2 cuentas → DELETE 204 → página con 1.
    const fetchFalso = simularFetch(respuestaJson(paginaDe([maria, jose])), sinContenido(), respuestaJson(paginaDe([jose])));
    const confirmar = vi.spyOn(window, 'confirm').mockReturnValue(true);
    const props = renderizarLista();
    await screen.findByText('María Fernández');

    // Act
    await userEvent.click(screen.getByRole('button', { name: 'Eliminar 1000000001' }));

    // Assert
    expect(confirmar).toHaveBeenCalledWith('¿Eliminar la cuenta 1000000001 de María Fernández?');
    await waitFor(() => expect(screen.queryByText('María Fernández')).not.toBeInTheDocument());
    expect(fetchFalso).toHaveBeenCalledTimes(3);
    expect(fetchFalso.mock.calls[1][1]?.method).toBe('DELETE');
    expect(props.onAviso).toHaveBeenCalledWith({ tipo: 'exito', texto: 'Cuenta 1000000001 eliminada.' });
  });

  it('Eliminar_NoConfirma_NoLlamaALaApi', async () => {
    // Arrange
    const fetchFalso = simularFetch(respuestaJson(paginaDe([maria])));
    vi.spyOn(window, 'confirm').mockReturnValue(false);
    const props = renderizarLista();
    await screen.findByText('María Fernández');

    // Act
    await userEvent.click(screen.getByRole('button', { name: 'Eliminar 1000000001' }));

    // Assert
    expect(fetchFalso).toHaveBeenCalledTimes(1);
    expect(props.onAviso).not.toHaveBeenCalled();
  });
});
