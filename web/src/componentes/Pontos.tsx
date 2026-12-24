import type { Ponto } from '../dados';
import { Termos, termosNovos } from './Explica';
import { Marca, Selo } from './Icones';
import { LinkDaProva } from './LinkDaProva';
import { Secao } from './Secao';
import estilo from './Pontos.module.css';

interface Props {
  titulo: string;
  pontos: Ponto[];
  /** As palavras a explicar em cada ponto, quando a tela já explicou alguma mais acima. */
  termos?: Record<string, string[]>;
}

/** Os pontos que não abrem o relatório, a consertar ou a manter: todos com a mesma cara. */
export function Pontos({ titulo, pontos, termos = termosNovos(pontos) }: Props) {
  if (pontos.length === 0) return null;
  return (
    <Secao titulo={titulo}>
      <ul className={estilo.pontos}>
        {pontos.map(ponto => (
          <li key={ponto.id}>
            <h3>
              <Marca sinal={ponto.sinal} /> {ponto.titulo}
            </h3>
            <p>{ponto.frase}</p>
            <p className={estilo.custo}>{ponto.efeito}</p>
            {ponto.treino && (
              <details>
                <summary>Treino: {ponto.treino.titulo}</summary>
                <p>{ponto.treino.frase}</p>
              </details>
            )}
            <div className={estilo.pe}>
              <Selo certeza={ponto.certeza} porque={ponto.porQueNaoMais} />
              <LinkDaProva ponto={ponto} />
            </div>
            <Termos ids={termos[ponto.id]} />
          </li>
        ))}
      </ul>
    </Secao>
  );
}
