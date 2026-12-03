// PARA USAR ESTE ARCHIVO
// Qué hace: formulario para crear (sin `cuenta`) o editar (con `cuenta`) una cuenta. Valida en el navegador con
//           las mismas reglas que la API y, si la API responde 400 o 409, pinta su mensaje bajo el campo.
// Dónde va: src/components/
// Depende de: api/cuentas.ts (crearCuenta, actualizarCuenta y ApiError).
// VA CONECTADO CON: CrearCuentaDto y ActualizarCuentaDto del proyecto 09 (mismas reglas y mismos mensajes).

import { useState } from 'react';
import type { FormEvent, ReactNode } from 'react';
import { ApiError, actualizarCuenta, crearCuenta, mensajeDeError } from '../api/cuentas';
import type { Cuenta, TipoCuenta } from '../api/cuentas';

interface Props {
  cuenta?: Cuenta; // sin cuenta = crear
  onGuardada: (mensaje: string) => void;
  onCancelar: () => void;
}

interface Valores {
  numeroCuenta: string;
  titular: string;
  tipo: TipoCuenta;
  saldoInicial: string; // texto del input; se convierte a número al enviar
  activa: boolean;
}

type Errores = Record<string, string[]>;

const CAMPOS = ['numeroCuenta', 'titular', 'tipo', 'saldoInicial', 'activa'];

// PASO 1: las mismas reglas y mensajes que la API (CuentaDtos.cs). La API valida igual: esto solo responde antes.
function validar(valores: Valores, esNueva: boolean): Errores {
  const errores: Errores = {};
  const numero = valores.numeroCuenta.trim();
  const titular = valores.titular.trim();

  if (esNueva) {
    if (!numero) errores.numeroCuenta = ['El número de cuenta es obligatorio.'];
    else if (!/^[0-9]{10}$/.test(numero)) errores.numeroCuenta = ['El número de cuenta debe tener exactamente 10 dígitos.'];

    const saldo = Number(valores.saldoInicial);
    if (valores.saldoInicial.trim() === '' || Number.isNaN(saldo)) errores.saldoInicial = ['Escribe el saldo inicial (0 si no tiene).'];
    else if (saldo < 0) errores.saldoInicial = ['El saldo inicial no puede ser negativo.'];
  }

  if (!titular) errores.titular = ['El titular es obligatorio.'];
  else if (titular.length < 3 || titular.length > 100) errores.titular = ['El titular debe tener entre 3 y 100 caracteres.'];

  return errores;
}

export function FormularioCuenta({ cuenta, onGuardada, onCancelar }: Props) {
  const esNueva = cuenta === undefined;
  const [valores, setValores] = useState<Valores>({
    numeroCuenta: cuenta?.numeroCuenta ?? '',
    titular: cuenta?.titular ?? '',
    tipo: cuenta?.tipo ?? 'Ahorro',
    saldoInicial: '0',
    activa: cuenta?.activa ?? true,
  });
  const [errores, setErrores] = useState<Errores>({});
  const [errorGeneral, setErrorGeneral] = useState<string | null>(null);
  const [guardando, setGuardando] = useState(false);

  function cambiar<K extends keyof Valores>(campo: K, valor: Valores[K]) {
    setValores((anteriores) => ({ ...anteriores, [campo]: valor }));
  }

  async function guardar(evento: FormEvent) {
    evento.preventDefault();

    // PASO 2: validar antes de llamar a la API.
    const encontrados = validar(valores, esNueva);
    setErrores(encontrados);
    setErrorGeneral(null);
    if (Object.keys(encontrados).length > 0) return;

    // PASO 3: llamar a la API con el botón deshabilitado (evita el doble envío).
    setGuardando(true);
    try {
      if (cuenta === undefined) {
        const creada = await crearCuenta({
          numeroCuenta: valores.numeroCuenta.trim(),
          titular: valores.titular.trim(),
          tipo: valores.tipo,
          saldoInicial: Number(valores.saldoInicial),
        });
        onGuardada(`Cuenta ${creada.numeroCuenta} creada.`);
      } else {
        await actualizarCuenta(cuenta.id, { titular: valores.titular.trim(), tipo: valores.tipo, activa: valores.activa });
        onGuardada(`Cuenta ${cuenta.numeroCuenta} actualizada.`);
      }
    } catch (error) {
      // PASO 4: 400 → cada mensaje bajo su campo; 409 (número repetido) → bajo el número; lo demás, arriba.
      if (error instanceof ApiError && error.status === 400) {
        setErrores(error.errores);
        // Claves que no son de ningún campo (por ejemplo "dto" si el JSON no se pudo leer) van arriba.
        const otros = Object.entries(error.errores)
          .filter(([campo]) => !CAMPOS.includes(campo))
          .flatMap(([, mensajes]) => mensajes);
        setErrorGeneral([error.message, ...otros].join(' '));
      } else if (error instanceof ApiError && error.status === 409) {
        setErrores({ numeroCuenta: [error.message] });
      } else {
        setErrorGeneral(mensajeDeError(error));
      }
      setGuardando(false);
    }
  }

  return (
    // noValidate: los mensajes son los nuestros (los de la API), no los del navegador.
    <form className="formulario" noValidate onSubmit={guardar}>
      <h2>{esNueva ? 'Nueva cuenta' : `Editar cuenta ${cuenta.numeroCuenta}`}</h2>

      {errorGeneral && (
        <p className="aviso aviso-error" role="alert">
          {errorGeneral}
        </p>
      )}

      <Campo id="numeroCuenta" etiqueta="Número de cuenta" errores={errores.numeroCuenta}>
        <input
          id="numeroCuenta"
          value={valores.numeroCuenta}
          inputMode="numeric"
          maxLength={10}
          disabled={!esNueva} // el número no se cambia al editar (la API no lo recibe en el PUT)
          aria-invalid={Boolean(errores.numeroCuenta)}
          onChange={(e) => cambiar('numeroCuenta', e.target.value)}
        />
      </Campo>

      <Campo id="titular" etiqueta="Titular" errores={errores.titular}>
        <input
          id="titular"
          value={valores.titular}
          maxLength={100}
          aria-invalid={Boolean(errores.titular)}
          onChange={(e) => cambiar('titular', e.target.value)}
        />
      </Campo>

      <Campo id="tipo" etiqueta="Tipo" errores={errores.tipo}>
        <select id="tipo" value={valores.tipo} onChange={(e) => cambiar('tipo', e.target.value as TipoCuenta)}>
          <option value="Ahorro">Ahorro</option>
          <option value="Corriente">Corriente</option>
        </select>
      </Campo>

      {esNueva ? (
        <Campo id="saldoInicial" etiqueta="Saldo inicial" errores={errores.saldoInicial}>
          <input
            id="saldoInicial"
            type="number"
            min="0"
            step="0.01"
            value={valores.saldoInicial}
            aria-invalid={Boolean(errores.saldoInicial)}
            onChange={(e) => cambiar('saldoInicial', e.target.value)}
          />
        </Campo>
      ) : (
        <div className="campo campo-check">
          <input id="activa" type="checkbox" checked={valores.activa} onChange={(e) => cambiar('activa', e.target.checked)} />
          <label htmlFor="activa">Cuenta activa</label>
        </div>
      )}

      <div className="botones">
        <button type="submit" disabled={guardando}>
          {guardando ? 'Guardando...' : 'Guardar'}
        </button>
        <button type="button" className="secundario" onClick={onCancelar}>
          Cancelar
        </button>
      </div>
    </form>
  );
}

// Etiqueta + control + mensajes de error de un campo.
function Campo({ id, etiqueta, errores, children }: { id: string; etiqueta: string; errores?: string[]; children: ReactNode }) {
  return (
    <div className="campo">
      <label htmlFor={id}>{etiqueta}</label>
      {children}
      {errores?.map((mensaje) => (
        <p key={mensaje} className="error-campo">
          {mensaje}
        </p>
      ))}
    </div>
  );
}
