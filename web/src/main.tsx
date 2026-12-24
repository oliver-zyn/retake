import { StrictMode } from 'react';
import { createRoot } from 'react-dom/client';
import './estilo/fontes.css';
import './estilo/tema.css';
import './estilo/base.css';
import { App } from './App';
import { api } from './dados/api';

const raiz = document.getElementById('raiz');
if (!raiz) throw new Error('Falta #raiz no index.html');

// O build tira daqui a condição e os exemplos junto com ela.
const fonte =
  import.meta.env.DEV && import.meta.env.MODE !== 'api' ? (await import('./dados/exemplos/fonte')).exemplos : api;

createRoot(raiz).render(
  <StrictMode>
    <App fonte={fonte} />
  </StrictMode>,
);
