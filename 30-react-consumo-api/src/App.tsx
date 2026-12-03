// PARA USAR ESTE ARCHIVO
// Qué hace: pantalla principal. Muestra la lista o el formulario (crear o editar) y los avisos de éxito o error.
//           El filtro vive aquí para que la página y los filtros sigan igual al volver del formulario.
// Dónde va: src/App.tsx
// Depende de: components/ListaCuentas.tsx y components/FormularioCuenta.tsx.

import { useState } from 'react';
import type { Cuenta, FiltroCuentas } from './api/cuentas';
import { FormularioCuenta } from './components/FormularioCuenta';
import { ListaCuentas } from './components/ListaCuentas';
import type { Aviso } from './components/ListaCuentas';

// CAMBIA AQUÍ: cuántas cuentas por página (la API devuelve como máximo 50).
const FILTRO_INICIAL: FiltroCuentas = { pagina: 1, tamanoPagina: 5 };

export default function App() {
  const [filtro, setFiltro] = useState<FiltroCuentas>(FILTRO_INICIAL);
  // null = lista; 'nueva' = formulario vacío; una Cuenta = formulario para editarla.
  const [edicion, setEdicion] = useState<Cuenta | 'nueva' | null>(null);
  const [aviso, setAviso] = useState<Aviso | null>(null);

  function abrirFormulario(cuenta: Cuenta | 'nueva') {
    setAviso(null);
    setEdicion(cuenta);
  }

  function alGuardar(mensaje: string) {
    // Al volver, la lista se monta de nuevo y su hook pide los datos actualizados.
    setEdicion(null);
    setAviso({ tipo: 'exito', texto: mensaje });
  }

  return (
    <main className="pagina">
      <header className="encabezado">
        <h1>Cuentas</h1>
        {edicion === null && (
          <button type="button" onClick={() => abrirFormulario('nueva')}>
            Nueva cuenta
          </button>
        )}
      </header>

      {aviso && (
        <div className={`aviso aviso-${aviso.tipo}`} role={aviso.tipo === 'error' ? 'alert' : 'status'}>
          <span>{aviso.texto}</span>
          <button type="button" className="cerrar" aria-label="Cerrar aviso" onClick={() => setAviso(null)}>
            ×
          </button>
        </div>
      )}

      {edicion === null ? (
        <ListaCuentas filtro={filtro} onCambiarFiltro={setFiltro} onEditar={abrirFormulario} onAviso={setAviso} />
      ) : (
        <FormularioCuenta
          // key: si se pasa de editar una cuenta a otra, el formulario arranca de cero con los datos de la nueva.
          key={edicion === 'nueva' ? 'nueva' : edicion.id}
          cuenta={edicion === 'nueva' ? undefined : edicion}
          onGuardada={alGuardar}
          onCancelar={() => setEdicion(null)}
        />
      )}
    </main>
  );
}
