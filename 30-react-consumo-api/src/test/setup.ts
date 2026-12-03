// PARA USAR ESTE ARCHIVO
// Qué hace: preparación común de los tests. Vitest lo carga antes de cada archivo de test (vite.config.ts → setupFiles).
// Depende de: @testing-library/jest-dom (toBeInTheDocument, toBeDisabled...) y @testing-library/react (cleanup).

import '@testing-library/jest-dom/vitest';
import { cleanup } from '@testing-library/react';
import { afterEach, vi } from 'vitest';

afterEach(() => {
  // SIN ESTO NO FUNCIONA: sin `globals: true` en Vitest, Testing Library no desmonta solo lo que se renderizó
  // y el siguiente test encuentra los elementos repetidos ("Found multiple elements...").
  cleanup();
  vi.unstubAllGlobals(); // quita el fetch falso de vi.stubGlobal
  vi.restoreAllMocks(); // quita los vi.spyOn (por ejemplo window.confirm)
});
