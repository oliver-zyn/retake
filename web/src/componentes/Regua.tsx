import type { Margem, Sinal } from '../dados';
import { Marca } from './Icones';
import estilo from './Regua.module.css';

interface Props {
  diferenca: number;
  margem: Margem;
  sinal: Sinal;
  maiorEMelhor?: boolean;
  /** Maior diferença que cabe na régua. Sem ela, cada linha usa a sua, porque as unidades são outras. */
  alcance?: number;
}

/** Folga para a faixa não encostar na borda. */
const FOLGA = 1.25;

export const alcanceDe = (margens: Margem[]) => Math.max(0, ...margens.flat().map(Math.abs));

/** Traço: os outros. Faixa: margem de 95%. Marca: você. À direita é sempre melhor. */
export function Regua({ diferenca, margem, sinal, maiorEMelhor = true, alcance = alcanceDe([margem]) }: Props) {
  const limite = alcance * FOLGA || 1;
  const direcao = maiorEMelhor ? 1 : -1;
  const posicao = (v: number) => Math.min(100, Math.max(0, 50 + (50 * direcao * v) / limite));
  const [a, b] = [posicao(margem[0]), posicao(margem[1])];
  const inicio = Math.min(a, b);

  return (
    <span className={estilo.regua} aria-hidden="true">
      <i
        className={`${estilo.faixa} ${sinal === 'incerto' ? estilo.aberta : ''}`}
        style={{ left: `${inicio}%`, width: `${Math.max(a, b) - inicio}%` }}
      />
      <i className={estilo.meio} />
      <Marca sinal={sinal} decorativa className={estilo.voce} style={{ left: `${posicao(diferenca)}%` }} />
    </span>
  );
}
