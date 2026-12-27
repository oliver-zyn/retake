import type { Mapas as Dados } from '../dados';
import { contagem } from '../formato';
import { Abre } from './Detalhe';
import estilo from './Mapas.module.css';

type Mapa = Dados['lista'][number];

const jogadas = ({ vitorias, derrotas, empates }: Mapa) => vitorias + derrotas + empates;

/** Cada ponto ocupa 10. Até tantas partidas os pontos ficam do mesmo tamanho; acima disso, todos os mapas encolhem juntos. */
const CABEM = 27;

function placar({ vitorias, derrotas, empates }: Mapa): string {
  const partes = [contagem(vitorias, 'vitória', 'vitórias'), contagem(derrotas, 'derrota', 'derrotas')];
  if (empates > 0) partes.push(contagem(empates, 'empate', 'empates'));
  return partes.join(', ');
}

/** Um ponto por partida. Só para ler: melhor e pior mapa aqui são dado, não julgamento. */
export function Mapas({ mapas }: { mapas: Dados }) {
  const lista = mapas.lista.filter(m => jogadas(m) > 0);
  if (lista.length === 0) return null;
  const cabem = Math.max(CABEM, ...lista.map(jogadas));

  return (
    <section aria-label="Mapas">
      <h2>
        <Abre titulo="Mapas" detalhe={<DetalheDosMapas mapas={mapas} />}>
          Mapas
        </Abre>
      </h2>
      <ul className={estilo.mapas}>
        {lista.map(mapa => (
          <li key={mapa.mapa}>
            <b>{mapa.mapa}</b>
            <span className="so-leitor">{placar(mapa)}</span>
            <Partidas mapa={mapa} cabem={cabem} />
            <span className={estilo.placar} aria-hidden="true">
              {mapa.vitorias}V {mapa.derrotas}D{mapa.empates > 0 && ` ${mapa.empates}E`}
            </span>
          </li>
        ))}
      </ul>
    </section>
  );
}

const pontos = (tipo: string | undefined, r: number, quantos: number, antes: number) =>
  Array.from({ length: quantos }, (_, i) => (
    <circle key={`${tipo} ${i}`} className={tipo} cx={5 + (antes + i) * 10} cy="5" r={r} />
  ));

function Partidas({ mapa, cabem }: { mapa: Mapa; cabem: number }) {
  return (
    <svg className={estilo.partidas} viewBox={`0 0 ${cabem * 10} 10`} preserveAspectRatio="xMinYMid" aria-hidden="true">
      {pontos(estilo.vitoria, 3.6, mapa.vitorias, 0)}
      {pontos(estilo.empate, 3, mapa.empates, mapa.vitorias)}
      {pontos(estilo.derrota, 1.7, mapa.derrotas, mapa.vitorias + mapa.empates)}
    </svg>
  );
}

function DetalheDosMapas({ mapas: { lista, melhor, pior, faltam } }: { mapas: Dados }) {
  const semDestaque = faltam ?? 'Ainda não dá para dizer qual é o melhor e qual é o pior.';
  return (
    <>
      <p className="lead">{melhor && pior ? `O melhor é ${melhor}. O pior é ${pior}.` : semDestaque}</p>
      <p>
        Cada ponto é uma partida: cheio é vitória, vazado é empate e pequeno é derrota. Os mapas vão do melhor para o
        pior.
      </p>
      <ul>
        {lista.map(mapa => (
          <li key={mapa.mapa}>
            <b>{mapa.mapa}</b>: {placar(mapa)}
          </li>
        ))}
      </ul>
    </>
  );
}
