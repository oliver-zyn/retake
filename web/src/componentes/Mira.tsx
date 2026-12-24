import type { Mira as Dados } from '../dados';
import { contagem } from '../formato';
import { Comparacao } from './Comparacao';
import { Secao } from './Secao';

export function Mira({ mira: { armas, elo } }: { mira: Dados }) {
  if (armas.length === 0) return null;
  return (
    <Secao
      titulo="Mira por arma"
      nota={`HS% de cada arma. Média de comparação: ${elo}. Conta todo tiro que acertou; o Tracker, por arma, só conta os tiros em quem você matou, e por isso mostra um HS% maior.`}
    >
      <Comparacao
        coluna="Arma"
        contra="Média"
        legenda="Traço: a média. À direita dele, melhor. Faixa: margem de erro."
        mesmaEscala
        linhas={armas.map(a => ({
          id: a.arma,
          nome: a.arma,
          detalhe: contagem(a.tiros, 'tiro', 'tiros'),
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
