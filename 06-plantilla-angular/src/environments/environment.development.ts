// PARA USAR ESTE ARCHIVO
// Qué hace: configuración de desarrollo. La usa `npm start` (ng serve).
// Dónde va: src/environments/
// SIN ESTO NO FUNCIONA: el bloque "fileReplacements" de angular.json (configurations > development), que cambia
// environment.ts por este archivo. Lo agrega `npx ng generate environments`; si falta, ng serve usa environment.ts.
export const environment = {
  production: false,
  // CAMBIA AQUÍ: URL base de la API local (proyecto 01 = puerto 5010), sin barra al final.
  // OJO: la API tiene que permitir por CORS el origen http://localhost:4200 o el navegador bloquea la respuesta.
  apiUrl: 'http://localhost:5010/api'
};
