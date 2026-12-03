// PARA USAR ESTE ARCHIVO
// Qué hace: hook que trae una página de cuentas cada vez que cambia el filtro, con estados de carga y error, y
//           cancela la petición anterior con AbortController si el filtro cambia antes de que llegue la respuesta.
// Dónde va: src/hooks/
// Depende de: api/cuentas.ts (listarCuentas).
// Uso: const { datos, cargando, error, recargar } = useCuentas({ pagina: 1, tamanoPagina: 5 });
// OJO: la regla react-hooks/set-state-in-effect (ESLint de la plantilla de Vite) no deja llamar setCargando(true)
//      al empezar el efecto. Por eso "cargando" se calcula: la última respuesta guardada es de otra petición.

import { useCallback, useEffect, useState } from 'react';
import { listarCuentas, mensajeDeError } from '../api/cuentas';
import type { Cuenta, FiltroCuentas, PaginaResultado } from '../api/cuentas';

interface Respuesta {
  clave: string; // a qué petición pertenece (filtros + número de recarga)
  datos: PaginaResultado<Cuenta> | null;
  error: string | null;
}

export function useCuentas(filtro: FiltroCuentas) {
  // PASO 1: dependencias primitivas. Con el objeto `filtro` como dependencia, un objeto nuevo en cada render
  //         dispara el efecto en cada render: peticiones sin fin hasta que la API responde 429.
  const { pagina, tamanoPagina, titular, tipo, activa } = filtro;
  const [recargas, setRecargas] = useState(0);
  const [respuesta, setRespuesta] = useState<Respuesta | null>(null);
  const clave = JSON.stringify([pagina, tamanoPagina, titular, tipo, activa, recargas]);

  // PASO 2: el efecto pide los datos; el estado solo se cambia en los callbacks, cuando llega la respuesta.
  useEffect(() => {
    const controlador = new AbortController();
    listarCuentas({ pagina, tamanoPagina, titular, tipo, activa }, controlador.signal)
      .then((datos) => {
        if (!controlador.signal.aborted) setRespuesta({ clave, datos, error: null });
      })
      .catch((error: unknown) => {
        // Cancelada por el cleanup: no es un error, ya hay otra petición en camino.
        if (!controlador.signal.aborted) setRespuesta({ clave, datos: null, error: mensajeDeError(error) });
      });

    // PASO 3: cleanup. Corre antes del siguiente efecto y al desmontar: cancela la petición vieja para que una
    //         respuesta lenta no pise a la nueva. En desarrollo, StrictMode monta, desmonta y vuelve a montar
    //         una vez para comprobar que este cleanup existe (en la pestaña Red se ve una petición cancelada).
    return () => controlador.abort();
  }, [clave, pagina, tamanoPagina, titular, tipo, activa]);

  // Volver a pedir la misma página (después de eliminar o con el botón Reintentar).
  const recargar = useCallback(() => setRecargas((n) => n + 1), []);

  const esDeEstaPeticion = respuesta !== null && respuesta.clave === clave;
  return {
    // Mientras llega la página nueva se siguen viendo los datos anteriores (la tabla no parpadea).
    datos: respuesta?.datos ?? null,
    cargando: !esDeEstaPeticion,
    error: esDeEstaPeticion ? respuesta.error : null,
    recargar,
  };
}
