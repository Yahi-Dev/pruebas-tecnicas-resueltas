/// <reference types="vitest/config" />
// PARA USAR ESTE ARCHIVO
// Qué hace: configuración de Vite (servidor de desarrollo en 5173) y de Vitest (tests con jsdom).
// Dónde va: raíz del proyecto.
// VA CONECTADO CON: Cors:OrigenesPermitidos de la API 09 (appsettings.json), que permite http://localhost:5173.

import react from '@vitejs/plugin-react';
import { defineConfig } from 'vite';

export default defineConfig({
  plugins: [react()],
  server: {
    port: 5173,
    // OJO: sin strictPort, si 5173 está ocupado Vite arranca en 5174 y la API lo bloquea por CORS.
    strictPort: true,
    // Alternativa a CORS (ver README): con este proxy el front llama a /api en su mismo origen y Vite reenvía.
    // proxy: { '/api': 'http://localhost:5090' },
  },
  test: {
    // SIN ESTO NO FUNCIONA: sin jsdom no hay `document` y Testing Library falla al renderizar.
    environment: 'jsdom',
    setupFiles: ['./src/test/setup.ts'],
  },
});
