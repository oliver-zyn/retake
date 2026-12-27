import { diferenca, partidas } from '../formato';
import { escala, type PropsDaForma } from './escala';
import { useMarcas } from './useMarcas';
import estilo from './Colunas.module.css';

/** O número fica em cima da coluna e precisa caber dentro do quadro. */
const FOLGA_DO_VALOR = 0.25;

export function Colunas({ rotulo, barras, textos, unidade }: PropsDaForma) {
  const { posicao, zero, trecho } = escala(barras, FOLGA_DO_VALOR);
  const { ativa, props, dica } = useMarcas(textos);

  return (
    <div>
      <div {...props} className={estilo.colunas} aria-label={`${rotulo}. Use as setas para ler cada coluna.`}>
        <i className={estilo.zero} style={{ bottom: `${zero}%` }} />
        {barras.map((b, i) => {
          const barra = trecho(0, b.valor);
          const haste = trecho(...b.margem);
          const topo = Math.max(zero, posicao(b.margem[1]));
          return (
            <div key={b.rotulo} data-marca className={`${estilo.coluna} ${ativa === i ? estilo.ativa : ''}`}>
              <i
                className={`${estilo.barra} ${b.destaque ? estilo.destaque : ''}`}
                style={{ bottom: `${barra.inicio}%`, height: `${barra.tamanho}%` }}
              />
              <i className={estilo.haste} style={{ bottom: `${haste.inicio}%`, height: `${haste.tamanho}%` }} />
              <span className={estilo.valor} style={{ bottom: `calc(${topo}% + 8px)` }}>
                {diferenca(b.valor, unidade)}
              </span>
            </div>
          );
        })}
      </div>
      <div className={estilo.eixo}>
        {barras.map(b => (
          <span key={b.rotulo}>
            <b>{b.rotulo}</b>
            {partidas(b.partidas)}
          </span>
        ))}
      </div>
      {dica}
    </div>
  );
}
