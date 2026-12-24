import type { Mira as Dados } from '../dados';
import { contagem } from '../formato';
import { Comparacao } from './Comparacao';
import { Secao } from './Secao';

export function Mira({ mira: { armas, elo, faltam }, nota = '' }: { mira: Dados; nota?: string }) {
  if (armas.length === 0 && !faltam) return null;
  return (
    <Secao
      titulo="Mira por arma"
      nota={`${nota} HS% de cada arma: dos tiros que acertaram quem você matou com ela, quantos foram na cabeça.${armas.length > 0 ? ` Média de comparação: ${elo}.` : ''}`.trim()}
    >
      {armas.length > 0 && (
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
      )}
      {faltam && <p className="apoio">{faltam}</p>}
    </Secao>
  );
}
