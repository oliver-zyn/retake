import type { PartidaDaSessao } from '../dados';
import estilo from './Tracos.module.css';

type Rounds = PartidaDaSessao['rounds'];

const PASSO = 10;
const VAO = 9;
const TRACO = 7;
const RODADAS_POR_LADO = 12;

/** A partida sem prorrogação ocupa isto. Quem a acompanha usa a mesma escala, também com menos rounds. */
const LARGURA_DE_24 = 252;

/**
 * Onde começa cada round. O vão marca a troca de lado no meio da partida e o começo da prorrogação; dentro dela, em que se
 * troca a cada round, não há vão.
 */
function lugares(rounds: Rounds): number[] {
  let x = -PASSO;
  let doMesmoLado = 0;
  return rounds.map(({ lado }, i) => {
    const trocou = i > 0 && lado !== rounds[i - 1]?.lado;
    x += PASSO + (trocou && doMesmoLado >= RODADAS_POR_LADO ? VAO : 0);
    doMesmoLado = trocou ? 1 : doMesmoLado + 1;
    return x;
  });
}

export const larguraDe = (rounds: Rounds) => Math.max(LARGURA_DE_24, (lugares(rounds).at(-1) ?? 0) + PASSO);

/** Um traço por round: para cima e claro, ganho; para baixo e vermelho, perdido. */
export function Tracos({
  rounds,
  largura,
  className = '',
}: {
  rounds: Rounds;
  largura: number;
  className?: string | undefined;
}) {
  const xs = lugares(rounds);
  const eixo = xs.map((x, i) => (x === (xs[i - 1] ?? -1) + PASSO ? `H${x + TRACO}` : `M${x} 24H${x + TRACO}`)).join('');
  const dosQue = (ganhou: boolean, traco: (x: number) => string) =>
    xs
      .filter((_, i) => rounds[i]?.ganhou === ganhou)
      .map(traco)
      .join('');
  return (
    <svg
      className={`${estilo.tracos} ${className}`}
      viewBox={`0 0 ${largura} 40`}
      preserveAspectRatio="xMinYMid"
      aria-hidden="true"
    >
      <path className={estilo.eixo} d={eixo} />
      <path className={estilo.ganhos} d={dosQue(true, x => `M${x} 21.5h5l3 -19h-5z`)} />
      <path className={estilo.perdidos} d={dosQue(false, x => `M${x + 1.2} 26.5h5l-1.5 9.5h-5z`)} />
    </svg>
  );
}
