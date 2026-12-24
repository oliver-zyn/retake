import type { Grafico } from '../dados';
import type { TextoDaDica } from './useMarcas';

export interface PropsDaForma {
  rotulo: string;
  barras: Grafico['barras'];
  textos: TextoDaDica[];
  unidade: Grafico['unidade'];
  /** Mostra a haste da margem e as partidas de cada barra. */
  prova: boolean;
  meta: { valor: number; texto: string } | null;
}

/** Altura mínima, em %, para um valor perto de zero ainda aparecer. */
const MENOR_BARRA = 0.8;

/** Leva valores para 0 a 100%, sempre com o zero dentro. A folga, em fração do total, abre espaço na ponta maior. */
export function escala({ barras, prova, meta }: Pick<PropsDaForma, 'barras' | 'prova' | 'meta'>, folga: number) {
  const pontos = [
    0,
    ...barras.flatMap(b => (prova ? [b.valor, ...b.margem] : [b.valor])),
    ...(meta ? [meta.valor] : []),
  ];
  const [menor, maior] = [Math.min(...pontos), Math.max(...pontos)];
  const total = maior - menor || 1;
  const min = menor < 0 ? menor - total * 0.04 : 0;
  const max = maior + total * folga;
  const posicao = (v: number) => (100 * (v - min)) / (max - min);
  return {
    posicao,
    zero: posicao(0),
    trecho(a: number, b: number) {
      const inicio = Math.min(posicao(a), posicao(b));
      return { inicio, tamanho: Math.max(MENOR_BARRA, Math.abs(posicao(a) - posicao(b))) };
    },
  };
}
