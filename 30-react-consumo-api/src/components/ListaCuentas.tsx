// PARA USAR ESTE ARCHIVO
// Qué hace: tabla de cuentas con filtros (titular, tipo, estado), paginación, Editar y Eliminar con confirmación,
//           y los estados cargando, error (con Reintentar) y sin resultados.
// Dónde va: src/components/
// Depende de: hooks/useCuentas.ts (trae la página) y api/cuentas.ts (eliminarCuenta).
// VA CONECTADO CON: App.tsx, que guarda el filtro para que no se pierda al ir al formulario y volver.

import { useState } from 'react';
import type { FormEvent } from 'react';
import { eliminarCuenta, mensajeDeError } from '../api/cuentas';
import type { Cuenta, FiltroCuentas, TipoCuenta } from '../api/cuentas';
import { useCuentas } from '../hooks/useCuentas';

export interface Aviso {
  tipo: 'exito' | 'error';
  texto: string;
}

interface Props {
  filtro: FiltroCuentas;
  onCambiarFiltro: (filtro: FiltroCuentas) => void;
  onEditar: (cuenta: Cuenta) => void;
  onAviso: (aviso: Aviso) => void;
}

// CAMBIA AQUÍ: moneda y formato del saldo (es-DO muestra RD$25,000.00).
const formatoSaldo = new Intl.NumberFormat('es-DO', { style: 'currency', currency: 'DOP' });

export function ListaCuentas({ filtro, onCambiarFiltro, onEditar, onAviso }: Props) {
  const { datos, cargando, error, recargar } = useCuentas(filtro);

  // PASO 1: los filtros se escriben aquí y se aplican con Buscar (no una petición por cada tecla).
  const [titular, setTitular] = useState(filtro.titular ?? '');
  const [tipo, setTipo] = useState<TipoCuenta | ''>(filtro.tipo ?? '');
  const [estado, setEstado] = useState(filtro.activa === undefined ? '' : String(filtro.activa));
  const [eliminando, setEliminando] = useState<number | null>(null);

  function buscar(evento: FormEvent) {
    evento.preventDefault();
    // Filtro nuevo = volver a la página 1.
    onCambiarFiltro({ ...filtro, pagina: 1, titular, tipo, activa: estado === '' ? undefined : estado === 'true' });
  }

  function limpiar() {
    setTitular('');
    setTipo('');
    setEstado('');
    onCambiarFiltro({ pagina: 1, tamanoPagina: filtro.tamanoPagina });
  }

  function irAPagina(pagina: number) {
    onCambiarFiltro({ ...filtro, pagina });
  }

  // PASO 2: eliminar con confirmación y recargar la página.
  async function eliminar(cuenta: Cuenta) {
    // OJO: window.confirm alcanza para la prueba; en una app real se usa un diálogo propio.
    if (!window.confirm(`¿Eliminar la cuenta ${cuenta.numeroCuenta} de ${cuenta.titular}?`)) return;

    setEliminando(cuenta.id);
    try {
      await eliminarCuenta(cuenta.id);
      onAviso({ tipo: 'exito', texto: `Cuenta ${cuenta.numeroCuenta} eliminada.` });
    } catch (e) {
      onAviso({ tipo: 'error', texto: mensajeDeError(e) }); // 404 si alguien ya la había borrado
    } finally {
      setEliminando(null);
    }

    // Si era la única fila de una página que no es la primera, se va a la anterior (esta quedaría vacía).
    if (datos && datos.items.length === 1 && datos.pagina > 1) irAPagina(datos.pagina - 1);
    else recargar();
  }

  return (
    <section>
      <form className="filtros" role="search" onSubmit={buscar}>
        <label>
          Titular
          <input value={titular} placeholder="Nombre o parte" onChange={(e) => setTitular(e.target.value)} />
        </label>
        <label>
          Tipo
          <select value={tipo} onChange={(e) => setTipo(e.target.value as TipoCuenta | '')}>
            <option value="">Todos</option>
            <option value="Ahorro">Ahorro</option>
            <option value="Corriente">Corriente</option>
          </select>
        </label>
        <label>
          Estado
          <select value={estado} onChange={(e) => setEstado(e.target.value)}>
            <option value="">Todas</option>
            <option value="true">Activas</option>
            <option value="false">Inactivas</option>
          </select>
        </label>
        <button type="submit">Buscar</button>
        <button type="button" className="secundario" onClick={limpiar}>
          Limpiar
        </button>
      </form>

      {/* PASO 3: estados de la pantalla. */}
      {cargando && <p className="cargando" role="status">Cargando cuentas...</p>}

      {error && (
        <div className="aviso aviso-error" role="alert">
          <span>{error}</span>
          <button type="button" onClick={recargar}>
            Reintentar
          </button>
        </div>
      )}

      {datos && datos.items.length === 0 && <p className="vacio">No hay cuentas con esos filtros.</p>}

      {datos && datos.items.length > 0 && (
        <table>
          <thead>
            <tr>
              <th>Número</th>
              <th>Titular</th>
              <th>Tipo</th>
              <th className="numero">Saldo</th>
              <th>Estado</th>
              <th>Creada</th>
              <th>Acciones</th>
            </tr>
          </thead>
          <tbody>
            {datos.items.map((cuenta) => (
              <tr key={cuenta.id}>
                <td>{cuenta.numeroCuenta}</td>
                <td>{cuenta.titular}</td>
                <td>{cuenta.tipo}</td>
                <td className="numero">{formatoSaldo.format(cuenta.saldo)}</td>
                <td>
                  <span className={cuenta.activa ? 'etiqueta activa' : 'etiqueta inactiva'}>
                    {cuenta.activa ? 'Activa' : 'Inactiva'}
                  </span>
                </td>
                {/* Solo la fecha (yyyy-MM-dd): la API la manda en UTC y a veces sin la Z final. */}
                <td>{cuenta.fechaCreacion.slice(0, 10)}</td>
                <td className="acciones">
                  <button type="button" className="secundario" aria-label={`Editar ${cuenta.numeroCuenta}`} onClick={() => onEditar(cuenta)}>
                    Editar
                  </button>
                  <button
                    type="button"
                    className="peligro"
                    aria-label={`Eliminar ${cuenta.numeroCuenta}`}
                    disabled={eliminando === cuenta.id}
                    onClick={() => eliminar(cuenta)}
                  >
                    Eliminar
                  </button>
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      )}

      {/* PASO 4: paginación con los datos que devuelve la API (pagina y totalPaginas). */}
      {datos && datos.totalPaginas > 0 && (
        <nav className="paginacion" aria-label="Paginación">
          <button type="button" disabled={cargando || datos.pagina <= 1} onClick={() => irAPagina(datos.pagina - 1)}>
            Anterior
          </button>
          <span>
            Página {datos.pagina} de {datos.totalPaginas} ({datos.totalRegistros} cuentas)
          </span>
          <button type="button" disabled={cargando || datos.pagina >= datos.totalPaginas} onClick={() => irAPagina(datos.pagina + 1)}>
            Siguiente
          </button>
        </nav>
      )}
    </section>
  );
}
