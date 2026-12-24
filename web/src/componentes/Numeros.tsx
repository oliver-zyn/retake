import type { Numero } from '../dados';
import { valor } from '../formato';
import { useExplicacao } from './Explica';
import { Marca } from './Icones';
import { Regua } from './Regua';
import { Secao } from './Secao';
import estilo from './Numeros.module.css';

interface Props {
  titulo: string;
  nota?: string;
  numeros: Numero[];
  /** Quais ficaram sem amostra, em uma frase. */
  faltam?: string | null;
}

/** Você contra os outros nove: em cada linha, o veredito em palavras. Ela abre com a explicação e a margem de erro. */
export function Numeros({ titulo, nota = '', numeros, faltam = null }: Props) {
  if (numeros.length === 0 && !faltam) return null;
  return (
    <Secao
      titulo={titulo}
      nota={`${nota} “Outros” é a média dos outros nove. Abra uma linha para ver o que o número quer dizer.`.trim()}
    >
      {numeros.length > 0 && (
        <ul className={estilo.lista} style={{ '--linhas': Math.ceil(numeros.length / 2) } as React.CSSProperties}>
          {numeros.map(numero => (
            <Linha key={numero.id} numero={numero} />
          ))}
        </ul>
      )}
      {faltam && <p className="apoio">{faltam}</p>}
    </Secao>
  );
}

function Linha({ numero }: { numero: Numero }) {
  const { id, nome, significado, outros, unidade, maiorEMelhor, sinal, veredito, detalhe, sempre } = numero;
  const explicacao = useExplicacao(id);
  return (
    <li>
      <details>
        <summary className={estilo.linha}>
          {/* O nome vem antes para quem ouve; na tela, o número fica à esquerda. */}
          <span className={estilo.nome}>
            <b>{nome}</b>
            <span>
              <Marca sinal={sinal} decorativa /> {veredito}
            </span>
            <small>{significado}</small>
          </span>
          <span className={estilo.numero}>
            <b>{valor(numero.valor, unidade)}</b>
            <small>outros {valor(outros, unidade)}</small>
          </span>
          {sempre && (
            <span className={estilo.sempre}>
              <span>{valor(sempre.valor, unidade)} em todas</span>
              <span>
                <Marca sinal={sempre.sinal} decorativa /> {sempre.veredito}
              </span>
            </span>
          )}
        </summary>
        <div className={estilo.aberta}>
          {explicacao && (
            <p>
              {explicacao.oQueE} {explicacao.exemplo}
            </p>
          )}
          <Regua diferenca={numero.valor - outros} margem={numero.margemDaDiferenca} {...{ sinal, maiorEMelhor }} />
          <p className="apoio menor">
            {sempre && `${sempre.detalhe} `}
            {detalhe} No desenho, o traço do meio é a média, e à direita dele é melhor.
          </p>
        </div>
      </details>
    </li>
  );
}
