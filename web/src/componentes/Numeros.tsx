import { use } from 'react';
import type { Numero } from '../dados';
import { Comparacao } from './Comparacao';
import { Explicacoes } from './Explica';
import { Secao } from './Secao';

export function Numeros({ titulo, nota = '', numeros }: { titulo: string; nota?: string; numeros: Numero[] }) {
  const explicacoes = use(Explicacoes);
  if (numeros.length === 0) return null;
  return (
    <Secao titulo={titulo} nota={`${nota} Abra uma linha para ver o que o número quer dizer.`.trim()}>
      <Comparacao
        contra="Os outros nove"
        linhas={numeros.map(n => {
          const explicacao = explicacoes.find(e => e.id === n.id);
          return {
            ...n,
            voce: n.valor,
            margem: n.margemDaDiferenca,
            explicacao: explicacao && `${explicacao.oQueE} ${explicacao.exemplo}`,
          };
        })}
      />
    </Secao>
  );
}
