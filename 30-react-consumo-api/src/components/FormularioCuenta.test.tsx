// PARA USAR ESTE ARCHIVO
// Qué hace: tests del formulario con fetch simulado: validación antes de llamar a la API, errores 400 y 409 de la
//           API bajo su campo, POST al crear y PUT al editar.
// Correr: npm test

import { render, screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { describe, expect, it, vi } from 'vitest';
import type { Cuenta } from '../api/cuentas';
import { cuentaDeEjemplo, respuestaJson, sinContenido } from '../test/respuestas';
import { FormularioCuenta } from './FormularioCuenta';

function simularFetch(...respuestas: Response[]) {
  const fetchFalso = vi.fn<typeof fetch>();
  for (const respuesta of respuestas) fetchFalso.mockResolvedValueOnce(respuesta);
  vi.stubGlobal('fetch', fetchFalso);
  return fetchFalso;
}

function renderizarFormulario(cuenta?: Cuenta) {
  const props = { cuenta, onGuardada: vi.fn(), onCancelar: vi.fn() };
  render(<FormularioCuenta {...props} />);
  return props;
}

async function llenarNuevaCuenta(numero: string, titular: string, saldo: string) {
  await userEvent.type(screen.getByLabelText('Número de cuenta'), numero);
  await userEvent.type(screen.getByLabelText('Titular'), titular);
  await userEvent.clear(screen.getByLabelText('Saldo inicial'));
  if (saldo) await userEvent.type(screen.getByLabelText('Saldo inicial'), saldo);
}

describe('FormularioCuenta', () => {
  it('Guardar_FormularioVacio_MuestraLosErroresYNoLlamaALaApi', async () => {
    // Arrange
    const fetchFalso = simularFetch();
    const props = renderizarFormulario();
    await userEvent.clear(screen.getByLabelText('Saldo inicial'));

    // Act
    await userEvent.click(screen.getByRole('button', { name: 'Guardar' }));

    // Assert
    expect(screen.getByText('El número de cuenta es obligatorio.')).toBeInTheDocument();
    expect(screen.getByText('El titular es obligatorio.')).toBeInTheDocument();
    expect(screen.getByText('Escribe el saldo inicial (0 si no tiene).')).toBeInTheDocument();
    expect(fetchFalso).not.toHaveBeenCalled();
    expect(props.onGuardada).not.toHaveBeenCalled();
  });

  it('Guardar_DatosFueraDeRegla_MuestraLosMismosMensajesQueLaApi', async () => {
    // Arrange
    const fetchFalso = simularFetch();
    renderizarFormulario();
    await llenarNuevaCuenta('123', 'Al', '-5');

    // Act
    await userEvent.click(screen.getByRole('button', { name: 'Guardar' }));

    // Assert
    expect(screen.getByText('El número de cuenta debe tener exactamente 10 dígitos.')).toBeInTheDocument();
    expect(screen.getByText('El titular debe tener entre 3 y 100 caracteres.')).toBeInTheDocument();
    expect(screen.getByText('El saldo inicial no puede ser negativo.')).toBeInTheDocument();
    expect(screen.getByLabelText('Número de cuenta')).toHaveAttribute('aria-invalid', 'true');
    expect(fetchFalso).not.toHaveBeenCalled();
  });

  it('Guardar_Api400_PintaCadaErrorBajoSuCampoYLosDemasArriba', async () => {
    // Arrange: el navegador lo dejó pasar, pero la API lo rechaza (por ejemplo, otra regla en el servidor).
    simularFetch(
      respuestaJson(
        {
          title: 'One or more validation errors occurred.',
          status: 400,
          errors: { titular: ['El titular no puede tener solo números.'], dto: ['The dto field is required.'] },
        },
        400,
      ),
    );
    const props = renderizarFormulario();
    await llenarNuevaCuenta('2000000001', '12345', '0');

    // Act
    await userEvent.click(screen.getByRole('button', { name: 'Guardar' }));

    // Assert
    expect(await screen.findByText('El titular no puede tener solo números.')).toBeInTheDocument();
    expect(screen.getByRole('alert')).toHaveTextContent('Hay datos inválidos. Revisa los campos marcados. The dto field is required.');
    expect(screen.getByRole('button', { name: 'Guardar' })).toBeEnabled();
    expect(props.onGuardada).not.toHaveBeenCalled();
  });

  it('Guardar_Api409_MuestraElMensajeBajoElNumeroDeCuenta', async () => {
    // Arrange
    simularFetch(
      respuestaJson(
        { title: 'Conflicto con un recurso existente', status: 409, detail: 'Ya existe una cuenta con el número 1000000001.', codigo: 'cuenta.numero_duplicado' },
        409,
      ),
    );
    renderizarFormulario();
    await llenarNuevaCuenta('1000000001', 'Otro Cliente', '0');

    // Act
    await userEvent.click(screen.getByRole('button', { name: 'Guardar' }));

    // Assert
    expect(await screen.findByText('Ya existe una cuenta con el número 1000000001.')).toBeInTheDocument();
    expect(screen.getByLabelText('Número de cuenta')).toHaveAttribute('aria-invalid', 'true');
  });

  it('Guardar_Api201_MandaElPostConLosDatosYAvisaQueSeCreo', async () => {
    // Arrange
    const fetchFalso = simularFetch(respuestaJson(cuentaDeEjemplo({ id: 13, numeroCuenta: '2000000001', titular: 'Cliente Nuevo' }), 201));
    const props = renderizarFormulario();
    await llenarNuevaCuenta('2000000001', '  Cliente Nuevo ', '1500.50');
    await userEvent.selectOptions(screen.getByLabelText('Tipo'), 'Corriente');

    // Act
    await userEvent.click(screen.getByRole('button', { name: 'Guardar' }));

    // Assert
    await waitFor(() => expect(props.onGuardada).toHaveBeenCalledWith('Cuenta 2000000001 creada.'));
    const opciones = fetchFalso.mock.calls[0][1];
    expect(opciones?.method).toBe('POST');
    expect(JSON.parse(String(opciones?.body))).toEqual({ numeroCuenta: '2000000001', titular: 'Cliente Nuevo', tipo: 'Corriente', saldoInicial: 1500.5 });
  });

  it('Guardar_EditandoUnaCuenta_MandaPutConTitularTipoYActiva', async () => {
    // Arrange
    const fetchFalso = simularFetch(sinContenido());
    const props = renderizarFormulario(cuentaDeEjemplo());
    expect(screen.getByLabelText('Número de cuenta')).toBeDisabled();
    expect(screen.getByLabelText('Titular')).toHaveValue('María Fernández');
    await userEvent.type(screen.getByLabelText('Titular'), ' de Peña');
    await userEvent.click(screen.getByLabelText('Cuenta activa'));

    // Act
    await userEvent.click(screen.getByRole('button', { name: 'Guardar' }));

    // Assert
    await waitFor(() => expect(props.onGuardada).toHaveBeenCalledWith('Cuenta 1000000001 actualizada.'));
    const [url, opciones] = fetchFalso.mock.calls[0];
    expect(String(url)).toMatch(/\/api\/v1\/cuentas\/1$/);
    expect(opciones?.method).toBe('PUT');
    expect(JSON.parse(String(opciones?.body))).toEqual({ titular: 'María Fernández de Peña', tipo: 'Ahorro', activa: false });
  });

  it('Cancelar_Click_AvisaAlPadreSinLlamarALaApi', async () => {
    // Arrange
    const fetchFalso = simularFetch();
    const props = renderizarFormulario();

    // Act
    await userEvent.click(screen.getByRole('button', { name: 'Cancelar' }));

    // Assert
    expect(props.onCancelar).toHaveBeenCalledOnce();
    expect(fetchFalso).not.toHaveBeenCalled();
  });
});
