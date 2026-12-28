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
    <section key={lugar.id} className={`faixa preta ${estilo.lugar}`} aria-label={lugar.titulo}>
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

/** Do centro do lugar até o meio do nome dele, na unidade do desenho. */
const ALTURA_DO_NOME = 13;

/** Acima do lugar e para o meio do mapa, a não ser que ali ele saia do desenho ou caia na letra de um site. */
export function ondeVaiONome({ largura, altura, lugar, sites }: Lugar['desenho']) {
  const paraOMeio = lugar.x < largura / 2 ? 1 : -1;
  const comprimento = 10 + lugar.nome.length * 3.4;
  const posicoes = [-1, 1].flatMap(vertical => [paraOMeio, -paraOMeio].map(lado => ({ lado, vertical })));
  const cabe = ({ lado, vertical }: { lado: number; vertical: number }) => {
    const y = lugar.y + vertical * ALTURA_DO_NOME;
    const [de, ate] = [lugar.x + lado * 10, lugar.x + lado * comprimento].toSorted((a, b) => a - b) as [number, number];
    const livre = sites.every(s => s.x < de - 4 || s.x > ate + 4 || Math.abs(s.y - y) > 8);
    return livre && de >= 0 && ate <= largura && y >= 4 && y <= altura - 4;
  };
  return posicoes.find(cabe) ?? { lado: paraOMeio, vertical: lugar.y < altura / 2 ? 1 : -1 };
}

function Desenho({ desenho }: { desenho: Lugar['desenho'] }) {
  const { largura, altura, chao, mortes, outras, lugar, sites } = desenho;
  const brilho = useId();
  const { lado, vertical } = ondeVaiONome(desenho);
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
      <path
        className={estilo.guia}
        d={`M${lugar.x + lado * 3} ${lugar.y + vertical * 5}l${lado * 4} ${vertical * 8}h${lado * 2}`}
      />
      <text
        className={estilo.nome}
        x={lugar.x + lado * 10}
        y={lugar.y + vertical * ALTURA_DO_NOME}
        textAnchor={lado > 0 ? 'start' : 'end'}
      >
        {lugar.nome}
      </text>
    </svg>
  );
}
