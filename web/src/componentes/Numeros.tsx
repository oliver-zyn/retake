import type { Numero } from '../dados';
import { Comparacao } from './Comparacao';
import { Secao } from './Secao';

export function Numeros({ titulo, nota, numeros }: { titulo: string; nota?: string; numeros: Numero[] }) {
  if (numeros.length === 0) return null;
  return (
    <Secao titulo={titulo} nota={nota}>
      <Comparacao
        coluna="Número"
        contra="Os outros nove"
        legenda="Traço: os outros. À direita dele, melhor. Faixa: margem de erro."
        linhas={numeros.map(n => ({
          id: n.id,
          nome: n.nome,
          voce: n.valor,
          outros: n.outros,
          unidade: n.unidade,
          margem: n.margemDaDiferenca,
          maiorEMelhor: n.maiorEMelhor,
          sinal: n.sinal,
          certeza: n.certeza,
        }))}
      />
    </Secao>
  );
}
