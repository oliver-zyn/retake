import { use } from 'react';
import type { Numero } from '../dados';
import { Comparacao } from './Comparacao';
import { Explicacoes } from './Explica';
import { Secao } from './Secao';

interface Props {
  titulo: string;
  nota?: string;
  numeros: Numero[];
  /** Quais ficaram sem amostra, em uma frase. */
  faltam?: string | null;
}

export function Numeros({ titulo, nota = '', numeros, faltam = null }: Props) {
  const explicacoes = use(Explicacoes);
  if (numeros.length === 0 && !faltam) return null;
  return (
    <Secao titulo={titulo} nota={`${nota} Abra uma linha para ver o que o número quer dizer.`.trim()}>
      {numeros.length > 0 && (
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
      )}
      {faltam && <p className="apoio">{faltam}</p>}
    </Secao>
  );
}
