import type { Grafico as Dados } from '../dados';
import { alvo, margemDoValor, partidas, valor } from '../formato';
import { Colunas } from './Colunas';
import { Deitadas } from './Deitadas';
import { VerTabela } from './Tabela';
import estilo from './Grafico.module.css';

interface Props {
  grafico: Dados;
  /** resumo: só as barras. prova: com a margem, as partidas, a meta e a tabela. */
  modo: 'resumo' | 'prova';
  meta?: number | null;
  sobreVermelho?: boolean;
}

const maiorPalavra = (texto: string) => Math.max(...texto.split(/\s+/).map(p => p.length));

/** Em pé só quando os nomes cabem embaixo de cada coluna numa tela de 360 px. */
const cabeEmPe = (barras: Dados['barras']) =>
  barras.length <= 4 && barras.every(b => b.rotulo.length <= 24 && maiorPalavra(b.rotulo) <= 9);

export function Grafico({ grafico, modo, meta = null, sobreVermelho = false }: Props) {
  const { titulo, legenda, unidade, barras } = grafico;
  if (barras.length === 0) return null;

  const Forma = cabeEmPe(barras) ? Colunas : Deitadas;
  const textos = barras.map(b => ({
    titulo: valor(b.valor, unidade),
    linhas: [b.rotulo, partidas(b.partidas), `margem ${margemDoValor(b.margem, unidade)}`],
  }));

  return (
    <figure className={`${estilo.grafico} ${sobreVermelho ? estilo.sobreVermelho : ''}`}>
      <figcaption>
        <b>{titulo}</b>
        <span>{legenda}</span>
      </figcaption>
      <Forma
        rotulo={titulo}
        barras={barras}
        textos={textos}
        unidade={unidade}
        prova={modo === 'prova'}
        meta={meta === null ? null : { valor: meta, texto: `meta ${alvo(meta, unidade)}` }}
      />
      {modo === 'prova' && (
        <VerTabela
          colunas={['', 'Valor', 'Margem de 95%', 'Partidas']}
          linhas={barras.map(b => ({
            id: b.rotulo,
            celulas: [b.rotulo, valor(b.valor, unidade), margemDoValor(b.margem, unidade), String(b.partidas)],
          }))}
        />
      )}
    </figure>
  );
}
