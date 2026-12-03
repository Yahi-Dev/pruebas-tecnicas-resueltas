import { StrictMode } from 'react';
import { createRoot } from 'react-dom/client';
import './index.css';
import App from './App.tsx';

// OJO: StrictMode (solo en desarrollo) monta, desmonta y vuelve a montar cada componente una vez para detectar
//      efectos sin cleanup. Por eso en la pestaña Red se ven dos GET al abrir la página: el primero cancelado.
createRoot(document.getElementById('root')!).render(
  <StrictMode>
    <App />
  </StrictMode>,
);
