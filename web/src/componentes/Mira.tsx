import type { Mira as Dados } from '../dados';
import { contagem } from '../formato';
import { Comparacao } from './Comparacao';
import { Secao } from './Secao';

export function Mira({ mira: { armas, elo } }: { mira: Dados }) {
  if (armas.length === 0) return null;
  return (
    <Secao
      titulo="Mira por arma"
      nota={`HS% de cada arma. Média de comparação: ${elo}. Conta os tiros que acertaram quem você matou com ela.`}
    >
      <Comparacao
        coluna="Arma"
        contra="Média"
        legenda="Traço: a média. À direita dele, melhor. Faixa: margem de erro."
        mesmaEscala
        linhas={armas.map(a => ({
          id: a.arma,
          nome: a.arma,
          detalhe: contagem(a.kills, 'kill', 'kills'),
          voce: a.valor,
          outros: a.media,
          unidade: 'porcento',
          margem: a.margemDaDiferenca,
          sinal: a.sinal,
          certeza: a.certeza,
        }))}
      />
    </Secao>
  );
}
