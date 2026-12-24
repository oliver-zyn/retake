import type { Evolucao } from '../dados';
import { alvo, dia, valor } from '../formato';
import { VerTabela } from './Tabela';
import { useMarcas } from './useMarcas';
import estilo from './Sessoes.module.css';
import grafico from './Grafico.module.css';

/** Passo redondo (1, 2 ou 5 vezes uma potência de dez) que divide o total em umas quatro partes. */
function passoDaGrade(total: number): number {
  const bruto = total / 4;
  const potencia = 10 ** Math.floor(Math.log10(bruto));
  const passo = [1, 2, 5, 10].find(n => n * potencia >= bruto) ?? 10;
  return passo * potencia;
}

function grade(valores: number[]) {
  const [menor, maior] = [Math.min(...valores), Math.max(...valores)];
  const passo = passoDaGrade(maior - menor || 1);
  const min = Math.floor(menor / passo) * passo;
  const max = Math.ceil(maior / passo) * passo;
  const linhas = Array.from({ length: Math.round((max - min) / passo) + 1 }, (_, i) => min + i * passo);
  const folga = passo * 0.3;
  const posicao = (v: number) => (100 * (v - min + folga)) / (max - min + 2 * folga);
  return { linhas, posicao };
}

/** Cada medida antes e depois da meta, com a média de cada trecho. */
export function Sessoes({ evolucao }: { evolucao: Evolucao }) {
  const { antes, depois, unidade, alvo: meta, janela, media, mediaAntes, rotuloJanela, tituloGrafico } = evolucao;
  const medidas = [...antes.map(m => ({ ...m, nova: false })), ...depois.map(m => ({ ...m, nova: true }))];
  const { ativa, props, dica } = useMarcas(
    medidas.map(m => ({
      titulo: valor(m.valor, unidade),
      linhas: [dia(m.data), m.nova ? 'com a meta' : 'antes da meta'],
    })),
  );
  if (medidas.length === 0) return null;

  const { linhas, posicao } = grade([...medidas.map(m => m.valor), meta]);
  const divisa = (100 * antes.length) / medidas.length;
  const mediaDe = (v: number) => `média ${valor(v, unidade)}`;

  return (
    <figure className={grafico.grafico}>
      <figcaption>
        <b>{tituloGrafico}</b>
        <span>Um ponto sozinho oscila muito: o que vale é a linha da média.</span>
      </figcaption>
      <div
        {...props}
        className={estilo.quadro}
        aria-label={`${tituloGrafico}, antes e com a meta. Use as setas para ler cada ponto.`}
      >
        {linhas.map(v => (
          <span
            key={v}
            className={`${estilo.grade} ${v === 0 ? estilo.zero : ''}`}
            style={{ bottom: `${posicao(v)}%` }}
          >
            <i>{alvo(v, unidade)}</i>
          </span>
        ))}
        {antes.length > 0 && depois.length > 0 && <i className={estilo.divisa} style={{ left: `${divisa}%` }} />}
        <span className={estilo.meta} style={{ bottom: `${posicao(meta)}%` }}>
          <em>meta {alvo(meta, unidade)}</em>
        </span>
        {antes.length > 0 && (
          <i
            className={estilo.media}
            style={{ left: 0, right: `${100 - divisa}%`, bottom: `${posicao(mediaAntes)}%` }}
          />
        )}
        {depois.length > 0 && media !== null && (
          <i className={estilo.media} style={{ left: `${divisa}%`, right: 0, bottom: `${posicao(media)}%` }} />
        )}
        {medidas.map((m, i) => (
          <i
            key={`${m.data} ${i}`}
            data-marca
            className={`${estilo.ponto} ${m.nova ? estilo.nova : ''} ${ativa === i ? estilo.ativa : ''}`}
            style={{ left: `${(100 * (i + 0.5)) / medidas.length}%`, bottom: `${posicao(m.valor)}%` }}
          />
        ))}
      </div>
      <div className={estilo.trechos}>
        {antes.length > 0 && (
          <span style={{ width: `${divisa}%` }}>
            <b>Antes da meta</b>
            {antes.length} {rotuloJanela}, {mediaDe(mediaAntes)}
          </span>
        )}
        {depois.length > 0 && (
          <span>
            <b>Com a meta</b>
            {depois.length} de {janela}
            {media !== null && `, ${mediaDe(media)}`}
          </span>
        )}
      </div>
      <VerTabela
        colunas={['Data', 'Trecho', 'Valor']}
        linhas={medidas
          .map((m, i) => ({
            id: String(i),
            celulas: [dia(m.data), m.nova ? 'com a meta' : 'antes', valor(m.valor, unidade)],
          }))
          .toReversed()}
      />
      {dica}
    </figure>
  );
}
