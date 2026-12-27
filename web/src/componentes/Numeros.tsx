import type { Numero, Sinal } from '../dados';
import { valor } from '../formato';
import { Abre } from './Detalhe';
import { useExplicacao } from './Explica';
import { Regua } from './Regua';
import estilo from './Numeros.module.css';

/** O veredito inteiro, que vem da análise, está no detalhe. */
const PALAVRA: Record<Sinal, string> = {
  forte: 'acima',
  fraco: 'abaixo',
  incerto: 'sem certeza',
  igual: 'na média',
};

/** Em FD, "abaixo" soaria como defeito num número que é bom quando é baixo. */
const AO_CONTRARIO: Partial<Record<Sinal, string>> = { forte: 'melhor', fraco: 'pior' };

export const palavraDo = (sinal: Sinal, maiorEMelhor = true) =>
  (maiorEMelhor ? undefined : AO_CONTRARIO[sinal]) ?? PALAVRA[sinal];

const nomeCurto = ({ id, nome }: Numero) => (id === 'trades' ? 'Trades' : nome);

interface Props {
  titulo: string;
  numeros: Numero[];
  /** Quais ficaram sem amostra, em uma frase. */
  faltam?: string | null;
  /** Ao lado do título. */
  filtro?: React.ReactNode;
  /** De que partidas são, e o que mudou nelas. */
  nota?: React.ReactNode;
}

/** Você e os outros nove. Cada número abre com o que ele quer dizer e a margem de erro. */
export function Numeros({ titulo, numeros, faltam = null, filtro, nota }: Props) {
  if (numeros.length === 0 && !faltam && !filtro) return null;
  return (
    <section className={`secao ${estilo.numeros}`} aria-label={titulo}>
      <div className={estilo.cabeca}>
        <h2>{titulo}</h2>
        {filtro}
      </div>
      {nota}
      {numeros.length > 0 && (
        <ul>
          {numeros.map(numero => (
            <li key={numero.id}>
              <Abre
                titulo={`${numero.nome}: ${valor(numero.valor, numero.unidade)}`}
                detalhe={<DetalheDoNumero numero={numero} />}
              >
                <strong>{valor(numero.valor, numero.unidade)}</strong> <span>{nomeCurto(numero)}</span>{' '}
                <small>outros {valor(numero.outros, numero.unidade)}</small>{' '}
                <small>{palavraDo(numero.sinal, numero.maiorEMelhor)}</small>
              </Abre>
            </li>
          ))}
        </ul>
      )}
      {faltam && <p className="apoio respiro">{faltam}</p>}
    </section>
  );
}

function DetalheDoNumero({ numero }: { numero: Numero }) {
  const { id, significado, outros, unidade, maiorEMelhor, sinal, veredito, detalhe, sempre } = numero;
  const explicacao = useExplicacao(id);
  return (
    <>
      <p className="lead">
        {veredito}. A média dos outros nove da partida é {valor(outros, unidade)}.
      </p>
      <p>{explicacao ? `${explicacao.oQueE} ${explicacao.exemplo}` : significado}</p>
      {sempre && (
        <p>
          Em todas as partidas: {valor(sempre.valor, unidade)}. {sempre.veredito}. {sempre.detalhe}
        </p>
      )}
      <Regua diferenca={numero.valor - outros} margem={numero.margemDaDiferenca} {...{ sinal, maiorEMelhor }} />
      <p>{detalhe} No desenho, o traço do meio é a média, e à direita dele é melhor.</p>
    </>
  );
}
