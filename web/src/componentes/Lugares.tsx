import { useId } from 'react';
import type { Lugar } from '../dados';
import { Abre } from './Detalhe';
import { DizerCerteza } from './Explica';
import estilo from './Lugares.module.css';

export const COMO_CONTAMOS_OS_LUGARES =
  'Os lugares do mapa são onde você morre fora do normal, já descontado o quanto você vai a cada um. O motivo é palpite: as partidas mostram onde, não por quê.';

/** Sem nenhum, a seção não existe: nem título, nem aviso. */
export function Lugares({ lugares }: { lugares: Lugar[] }) {
  return lugares.map(lugar => (
    <section key={lugar.id} className={`secao ${estilo.lugar}`} aria-label={lugar.titulo}>
      <div className={estilo.texto}>
        <h2>
          <Abre
            titulo={lugar.titulo}
            className="esticado"
            detalhe={
              <>
                <p className="lead">{lugar.frase}</p>
                <p>{lugar.rever}</p>
                <p>{lugar.desenho.legenda}</p>
                <DizerCerteza certeza={lugar.certeza} porque={lugar.porQueNaoMais} />
                <p>{COMO_CONTAMOS_OS_LUGARES}</p>
              </>
            }
          >
            {lugar.chamada}
          </Abre>
        </h2>
        <p>{lugar.curta}</p>
      </div>
      <Desenho desenho={lugar.desenho} />
    </section>
  ));
}

function Desenho({ desenho }: { desenho: Lugar['desenho'] }) {
  const { largura, altura, chao, mortes, outras, lugar, sites } = desenho;
  const brilho = useId();
  // O nome vai para o lado do meio do mapa, onde sempre cabe
  const paraADireita = lugar.x < largura / 2;
  const lado = paraADireita ? 1 : -1;
  return (
    <svg className={estilo.desenho} viewBox={`0 0 ${largura} ${altura}`} role="img" aria-label={desenho.descricao}>
      <radialGradient id={brilho}>
        <stop offset="0" />
        <stop offset="1" stopOpacity="0" />
      </radialGradient>
      <path className={estilo.chao} d={chao} />
      <path className={estilo.outras} d={outras} />
      {sites.map(({ nome, x, y }) => (
        <text key={nome} className={estilo.site} x={x} y={y}>
          {nome}
        </text>
      ))}
      <circle cx={lugar.x} cy={lugar.y} r="16" fill={`url(#${brilho})`} />
      <path className={estilo.mortes} d={mortes} />
      <path className={estilo.guia} d={`M${lugar.x + lado * 3} ${lugar.y - 5}l${lado * 4} -8h${lado * 2}`} />
      <text
        className={estilo.nome}
        x={lugar.x + lado * 10}
        y={lugar.y - 13}
        textAnchor={paraADireita ? 'start' : 'end'}
      >
        {lugar.nome}
      </text>
    </svg>
  );
}
