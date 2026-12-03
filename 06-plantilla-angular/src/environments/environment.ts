// PARA USAR ESTE ARCHIVO
// Qué hace: configuración de producción. La usa `ng build` (por defecto compila en production).
// Dónde va: src/environments/ (lo crea `npx ng generate environments`).
// VA CONECTADO CON: productos/producto.service.ts, que arma la URL con environment.apiUrl.
// OJO: en el código importa SIEMPRE este archivo ('environments/environment'), nunca el .development.ts.
// En desarrollo Angular lo cambia solo por environment.development.ts (fileReplacements de angular.json).
export const environment = {
  production: true,
  // CAMBIA AQUÍ: URL base de la API publicada, sin barra al final.
  apiUrl: 'http://localhost:5010/api'
};
