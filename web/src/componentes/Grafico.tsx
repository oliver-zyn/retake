import type { Grafico as Dados, Sinal } from '../dados';
import { diferenca, margemDaDiferenca, partidas, valor } from '../formato';
import { Colunas } from './Colunas';
import { Deitadas } from './Deitadas';
import { Pares } from './Pares';
import { VerTabela } from './Tabela';
import estilo from './Grafico.module.css';

interface Props {
  grafico: Dados;
  /** O do ponto: dá a cor da barra em destaque. */
  sinal: Sinal;
}

const maiorPalavra = (texto: string) => Math.max(...texto.split(/\s+/).map(p => p.length));

/** Em pé só quando os nomes cabem embaixo de cada coluna numa tela de 360 px. */
const cabeEmPe = (barras: Dados['barras']) =>
  barras.length <= 4 && barras.every(b => b.rotulo.length <= 24 && maiorPalavra(b.rotulo) <= 9);

export function Grafico({ grafico, sinal }: Props) {
  const { titulo, legenda, unidade, barras } = grafico;

  const comTaxas = barras.every(b => b.taxas);
  const Forma = comTaxas ? Pares : cabeEmPe(barras) ? Colunas : Deitadas;
  const textos = barras.map(({ rotulo, taxas, ...b }) => ({
    titulo: taxas
      ? `${valor(taxas.voce, unidade)} contra ${valor(taxas.outros, unidade)}`
      : diferenca(b.valor, unidade),
    linhas: [
      rotulo,
      partidas(b.partidas),
      ...(taxas ? [`diferença de ${diferenca(b.valor, unidade)}`] : []),
      `margem ${margemDaDiferenca(b.margem, unidade)}`,
    ],
  }));

  return (
    <figure className={`${estilo.grafico} ${estilo[sinal]}`}>
      <figcaption>
        <b>{titulo}</b>
        <span>
          {legenda}
          {!comTaxas && ' O traço fino é a margem de erro.'}
        </span>
      </figcaption>
      <Forma rotulo={titulo} barras={barras} textos={textos} unidade={unidade} />
      <VerTabela
        colunas={['', ...(comTaxas ? ['Você', 'Outros'] : []), 'Diferença', 'Margem de erro', 'Partidas']}
        linhas={barras.map(({ rotulo, taxas, ...b }) => ({
          id: rotulo,
          celulas: [
            rotulo,
            ...(taxas ? [valor(taxas.voce, unidade), valor(taxas.outros, unidade)] : []),
            diferenca(b.valor, unidade),
            margemDaDiferenca(b.margem, unidade),
            String(b.partidas),
          ],
        }))}
      />
    </figure>
  );
}
