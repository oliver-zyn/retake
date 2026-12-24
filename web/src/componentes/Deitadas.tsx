import { diferenca, partidas } from '../formato';
import { escala, type PropsDaForma } from './escala';
import { useMarcas } from './useMarcas';
import estilo from './Deitadas.module.css';

/** As mesmas barras em linhas: cabe qualquer quantidade delas e nome comprido, também no celular. */
export function Deitadas({ rotulo, barras, textos, unidade, prova }: PropsDaForma) {
  const { zero, trecho } = escala({ barras, prova }, 0.04);
  const { ativa, props, dica } = useMarcas(textos, 'y');

  return (
    <div className={estilo.quadro}>
      <div {...props} className={estilo.linhas} aria-label={`${rotulo}. Use as setas para ler cada linha.`}>
        {barras.map((b, i) => {
          const barra = trecho(0, b.valor);
          const haste = trecho(...b.margem);
          return (
            <div key={b.rotulo} data-marca className={`${estilo.linha} ${ativa === i ? estilo.ativa : ''}`}>
              <span className={estilo.nome}>
                <b>{b.rotulo}</b>
                {prova && partidas(b.partidas)}
              </span>
              <span className={estilo.trilho}>
                <i
                  className={`${estilo.barra} ${b.destaque ? estilo.destaque : ''}`}
                  style={{ left: `${barra.inicio}%`, width: `${barra.tamanho}%` }}
                />
                {prova && (
                  <i className={estilo.haste} style={{ left: `${haste.inicio}%`, width: `${haste.tamanho}%` }} />
                )}
                <i className={estilo.zero} style={{ left: `${zero}%` }} />
              </span>
              <span className={estilo.valor}>{diferenca(b.valor, unidade)}</span>
            </div>
          );
        })}
      </div>
      {dica}
    </div>
  );
}
