import { createContext, use } from 'react';
import type { Explicacao } from '../dados';
import estilo from './Explica.module.css';

/** As palavras que o relatório aberto explica, para qualquer parte da tela. */
export const Explicacoes = createContext<Explicacao[]>([]);

export const useExplicacao = (id: string) => use(Explicacoes).find(e => e.id === id);

/** As palavras de um ponto, cada uma com a explicação que abre no lugar. */
export function Termos({ ids }: { ids: string[] }) {
  const explicacoes = use(Explicacoes).filter(e => ids.includes(e.id));
  if (explicacoes.length === 0) return null;
  return (
    <div className={estilo.termos}>
      {explicacoes.map(({ id, nome, oQueE, exemplo }) => (
        <details key={id}>
          <summary>O que é {nome}</summary>
          <p>
            {oQueE} {exemplo}
          </p>
        </details>
      ))}
    </div>
  );
}
