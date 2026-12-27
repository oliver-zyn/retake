import { createContext, use } from 'react';
import type { Certeza, Explicacao } from '../dados';

/** As palavras que o relatório aberto explica, para qualquer parte da tela. */
export const Explicacoes = createContext<Explicacao[]>([]);

export const useExplicacao = (id: string) => use(Explicacoes).find(e => e.id === id);

/** As palavras de um ponto que quem está chegando não conhece. */
export function Termos({ ids }: { ids: string[] }) {
  return use(Explicacoes)
    .filter(e => ids.includes(e.id))
    .map(({ id, nome, oQueE, exemplo }) => (
      <p key={id}>
        <b>{nome}.</b> {oQueE} {exemplo}
      </p>
    ));
}

const NOME: Record<Certeza, string> = { alta: 'alta', media: 'média', baixa: 'baixa' };

interface PropsDaCerteza {
  certeza: Certeza;
  /** Nulo na certeza alta. */
  porque: string | null;
  nivel?: 'h2' | 'h3';
}

export function DizerCerteza({ certeza, porque, nivel: Nivel = 'h3' }: PropsDaCerteza) {
  const explicacao = useExplicacao('certeza');
  return (
    <>
      <Nivel>Certeza {NOME[certeza]}</Nivel>
      {porque && <p>{porque}</p>}
      {explicacao && (
        <p>
          {explicacao.oQueE} {explicacao.exemplo}
        </p>
      )}
    </>
  );
}
