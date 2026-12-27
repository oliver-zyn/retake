import type { Lugar } from '../dados';
import { Selo } from './Icones';
import { Secao } from './Secao';
import estilo from './Lugares.module.css';

const NOTA =
  'Onde você morre fora do normal, já descontado o quanto você vai a cada lugar. O motivo é palpite: as partidas mostram onde, não por quê.';

/** Quase todo relatório não tem nenhum, e aí a seção não existe. */
export function Lugares({ lugares }: { lugares: Lugar[] }) {
  if (lugares.length === 0) return null;
  return (
    <Secao titulo="Lugares para rever" nota={NOTA}>
      <ul className={estilo.lugares}>
        {lugares.map(lugar => (
          <li key={lugar.id}>
            <div>
              <h3>{lugar.titulo}</h3>
              <p>{lugar.frase}</p>
              <p className={estilo.rever}>{lugar.rever}</p>
              <Selo certeza={lugar.certeza} porque={lugar.porQueNaoMais} />
            </div>
            <Desenho desenho={lugar.desenho} />
          </li>
        ))}
      </ul>
    </Secao>
  );
}

function Desenho({ desenho }: { desenho: Lugar['desenho'] }) {
  const { largura, altura, chao, mortes, outras, sites } = desenho;
  return (
    <figure className={estilo.desenho}>
      <svg viewBox={`0 0 ${largura} ${altura}`} role="img" aria-label={desenho.descricao}>
        <path className={estilo.chao} d={chao} />
        <path className={estilo.outras} d={outras} />
        {sites.map(({ nome, x, y }) => (
          <text key={nome} x={x} y={y}>
            {nome}
          </text>
        ))}
        <path className={estilo.borda} d={mortes} />
        <path className={estilo.mortes} d={mortes} />
      </svg>
      <figcaption>{desenho.legenda}</figcaption>
    </figure>
  );
}
