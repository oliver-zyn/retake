import { diferenca, margemDaDiferenca, partidas, valor } from '../formato';
import type { PropsDaForma } from './escala';
import { useMarcas } from './useMarcas';
import estilo from './Pares.module.css';

/** Duas barras por linha, a do jogador e a dos outros, a partir do zero: o nome e o número ficam ao lado de cada uma. */
export function Pares({ rotulo, barras, textos, unidade, prova }: PropsDaForma) {
  const { ativa, props, dica } = useMarcas(textos, 'y');
  const maior = Math.max(...barras.flatMap(({ taxas }) => (taxas ? [taxas.voce, taxas.outros] : []))) || 1;

  return (
    <div>
      <div {...props} className={estilo.pares} aria-label={`${rotulo}. Use as setas para ler cada par.`}>
        {barras.map(({ rotulo: nome, taxas, destaque, ...b }, i) => (
          <div
            key={nome}
            data-marca
            className={`${estilo.par} ${destaque ? estilo.doPonto : ''} ${ativa === i ? estilo.ativa : ''}`}
          >
            <p className={estilo.nome}>
              <b>{nome}</b> {prova && partidas(b.partidas)}
              {destaque && <span className="so-leitor"> É o deste ponto.</span>}
            </p>
            {taxas &&
              (['voce', 'outros'] as const).map(quem => (
                <p key={quem} className={estilo.linha}>
                  <span>{quem === 'voce' ? 'você' : 'outros'}</span>{' '}
                  <span className={estilo.trilho}>
                    <i
                      className={`${estilo[quem]} ${destaque && quem === 'voce' ? estilo.destaque : ''}`}
                      style={{ width: `${(100 * taxas[quem]) / maior}%` }}
                    />
                  </span>{' '}
                  <b>{valor(taxas[quem], unidade)}</b>
                </p>
              ))}
            {prova && (
              <p className={estilo.conta}>
                Diferença de {diferenca(b.valor, unidade)}, com margem {margemDaDiferenca(b.margem, unidade)}.
              </p>
            )}
          </div>
        ))}
      </div>
      {dica}
    </div>
  );
}
