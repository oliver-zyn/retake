import { createContext, use } from 'react';
import type { Explicacao, Ponto } from '../dados';
import estilo from './Explica.module.css';

/** As palavras que o relatório aberto explica, para qualquer parte da tela. */
export const Explicacoes = createContext<Explicacao[]>([]);

export const useExplicacao = (id: string) => use(Explicacoes).find(e => e.id === id);

/** Em cada ponto, só as palavras que os de cima ainda não explicaram. */
export function termosNovos(pontos: Ponto[]): Record<string, string[]> {
  const ditos = new Set<string>();
  return Object.fromEntries(
    pontos.map(({ id, termos }) => {
      const novos = termos.filter(t => !ditos.has(t));
      for (const t of novos) ditos.add(t);
      return [id, novos];
    }),
  );
}

/** As palavras de um ponto, cada uma com a explicação que abre no lugar. */
export function Termos({ ids = [] }: { ids: string[] | undefined }) {
  const explicacoes = use(Explicacoes).filter(e => ids.includes(e.id));
  if (explicacoes.length === 0) return null;
  return (
    <div className={estilo.termos}>
      {explicacoes.map(({ id, nome, oQueE, exemplo }) => (
        <details key={id}>
          <summary>{nome}: o que é</summary>
          <p>
            {oQueE} {exemplo}
          </p>
        </details>
      ))}
    </div>
  );
}
