// Tipo de las variables de .env que usa la app (sin esto, import.meta.env.VITE_API_URL queda como `any`).
// OJO: este archivo no lleva import ni export; si los tuviera, la interfaz dejaría de sumarse a la de Vite.
interface ImportMetaEnv {
  readonly VITE_API_URL?: string;
}
