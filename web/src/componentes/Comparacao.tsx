import type { Margem, Numero, Sinal, Unidade } from '../dados';
import { valor } from '../formato';
import { Marca } from './Icones';
import { alcanceDe, Regua } from './Regua';
import estilo from './Comparacao.module.css';

export interface LinhaDeComparacao {
  id: string;
  nome: string;
  /** Sempre à vista, embaixo do nome: o que é, ou o tamanho da amostra. */
  significado: string;
  voce: number;
  outros: number;
  unidade: Unidade;
  margem: Margem;
  maiorEMelhor?: boolean;
  sinal: Sinal;
  veredito: string;
  detalhe: string;
  /** O mesmo número em todas as partidas, quando os outros são só das últimas. */
  sempre?: Numero['sempre'];
  /** O que aparece primeiro quando a linha abre. */
  explicacao?: string | undefined;
}

interface Props {
  /** Contra quem se compara, no cabeçalho. */
  contra: string;
  linhas: LinhaDeComparacao[];
  /** Todas as linhas na mesma régua. Só faz sentido quando a unidade é uma só. */
  mesmaEscala?: boolean;
}

/** Você contra uma média: em cada linha, o veredito em palavras. Ela abre com a explicação e a margem de erro. */
export function Comparacao({ contra, linhas, mesmaEscala = false }: Props) {
  const alcance = mesmaEscala ? { alcance: alcanceDe(linhas.map(l => l.margem)) } : {};
  return (
    <>
      <div className={`${estilo.linha} ${estilo.cabeca}`} aria-hidden="true">
        <span />
        <span>Você</span>
        <span>{contra}</span>
      </div>
      <ul className={estilo.lista}>
        {linhas.map(
          ({ id, nome, significado, voce, outros, unidade, margem, maiorEMelhor = true, sinal, sempre, ...textos }) => (
            <li key={id}>
              <details>
                <summary className={estilo.linha}>
                  <span className={estilo.nome}>
                    <b>{nome}</b>
                    <small>{significado}</small>
                  </span>
                  <b className={estilo.valor}>{valor(voce, unidade)}</b>
                  <span className={estilo.outros}>
                    <span className={estilo.contra}>contra </span>
                    {valor(outros, unidade)}
                  </span>
                  <span className={estilo.veredito}>
                    <Marca sinal={sinal} decorativa /> {textos.veredito}
                  </span>
                  {sempre && (
                    <span className={estilo.sempre}>
                      <span>{valor(sempre.valor, unidade)} em todas</span>
                      <span className={estilo.veredito}>
                        <Marca sinal={sempre.sinal} decorativa /> {sempre.veredito}
                      </span>
                    </span>
                  )}
                </summary>
                <div className={estilo.aberta}>
                  {textos.explicacao && <p>{textos.explicacao}</p>}
                  <Regua diferenca={voce - outros} {...{ margem, sinal, maiorEMelhor, ...alcance }} />
                  <p className="apoio menor">
                    {sempre && `${sempre.detalhe} `}
                    {textos.detalhe} No desenho, o traço do meio é a média, e à direita dele é melhor.
                  </p>
                </div>
              </details>
            </li>
          ),
        )}
      </ul>
    </>
  );
}
