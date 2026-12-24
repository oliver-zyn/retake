import type { Ponto } from '../dados';
import { valorCurto } from '../formato';
import { Termos, termosNovos } from './Explica';
import { Marca, Selo } from './Icones';
import { LinkDaProva } from './LinkDaProva';
import { Secao } from './Secao';
import estilo from './Fortes.module.css';

/** O saldo só diz algo como diferença, e é dela que a frase ao lado fala. */
const grande = ({ valor, referencia, unidade }: Ponto) =>
  valorCurto(unidade === 'saldo' ? valor - referencia : valor, unidade);

interface Props {
  titulo: string;
  pontos: Ponto[];
  /** As palavras a explicar em cada ponto, quando a tela já explicou alguma mais acima. */
  termos?: Record<string, string[]>;
}

export function Fortes({ titulo, pontos, termos = termosNovos(pontos) }: Props) {
  if (pontos.length === 0) return null;
  return (
    <Secao titulo={titulo}>
      <ul className={estilo.fortes}>
        {pontos.map(ponto => (
          <li key={ponto.id}>
            <span className={`numerao ${estilo.valor}`}>{grande(ponto)}</span>
            <div>
              <h3>
                <Marca sinal={ponto.sinal} />
                {ponto.titulo}
              </h3>
              <p>
                {ponto.frase} {ponto.efeito}
              </p>
              <div className={estilo.pe}>
                <Selo certeza={ponto.certeza} porque={ponto.porQueNaoMais} />
                <LinkDaProva ponto={ponto} />
              </div>
              <Termos ids={termos[ponto.id]} />
            </div>
          </li>
        ))}
      </ul>
    </Secao>
  );
}
