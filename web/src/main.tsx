import { StrictMode } from 'react';
import { createRoot } from 'react-dom/client';
import './estilo/fontes.css';
import './estilo/tema.css';
import './estilo/base.css';
import { App } from './App';
import { dados } from './dados';

const raiz = document.getElementById('raiz');
if (!raiz) throw new Error('Falta #raiz no index.html');

createRoot(raiz).render(
  <StrictMode>
    <App fonte={dados} />
  </StrictMode>,
);
