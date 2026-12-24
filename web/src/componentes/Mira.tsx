import type { Mira as Dados } from '../dados';
import { contagem } from '../formato';
import { Comparacao } from './Comparacao';
import { Secao } from './Secao';

export function Mira({ mira: { armas, elo } }: { mira: Dados }) {
  if (armas.length === 0) return null;
  return (
    <Secao
      titulo="Mira por arma"
      nota={`HS% de cada arma: dos tiros que acertaram quem você matou com ela, quantos foram na cabeça. Média de comparação: ${elo}.`}
    >
      <Comparacao
        contra="Média"
        mesmaEscala
        linhas={armas.map(a => ({
          ...a,
          id: a.arma,
          nome: a.arma,
          significado: contagem(a.kills, 'kill', 'kills'),
          voce: a.valor,
          outros: a.media,
          unidade: 'porcento',
          margem: a.margemDaDiferenca,
        }))}
      />
    </Secao>
  );
}
