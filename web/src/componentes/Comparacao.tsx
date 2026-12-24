import type { Certeza, Margem, Sinal, Unidade } from '../dados';
import { margemDaDiferenca, valor } from '../formato';
import { Marca, Selo } from './Icones';
import { alcanceDe, Regua } from './Regua';
import { VerTabela } from './Tabela';
import estilo from './Comparacao.module.css';

export interface LinhaDeComparacao {
  id: string;
  nome: string;
  detalhe?: string;
  voce: number;
  outros: number;
  unidade: Unidade;
  margem: Margem;
  maiorEMelhor?: boolean;
  sinal: Sinal;
  certeza: Certeza;
}

interface Props {
  /** O que cada linha é: "Número", "Arma". */
  coluna: string;
  /** Contra quem se compara, no cabeçalho. */
  contra: string;
  legenda: string;
  linhas: LinhaDeComparacao[];
  /** Todas as linhas na mesma régua. Só faz sentido quando a unidade é uma só. */
  mesmaEscala?: boolean;
}

/** Você contra uma média, linha por linha, com a margem de erro. */
export function Comparacao({ coluna, contra, legenda, linhas, mesmaEscala = false }: Props) {
  const alcance = mesmaEscala ? { alcance: alcanceDe(linhas.map(l => l.margem)) } : {};
  const temDetalhe = linhas.some(l => l.detalhe);
  return (
    <>
      <div className={`${estilo.linha} ${estilo.cabeca}`} aria-hidden="true">
        <span>{coluna}</span>
        <span>Você</span>
        <span>{contra}</span>
        <span>{legenda}</span>
      </div>
      <ul>
        {linhas.map(({ id, nome, detalhe, voce, outros, unidade, margem, maiorEMelhor = true, sinal, certeza }) => (
          <li key={id} className={estilo.linha}>
            <span>
              <Marca sinal={sinal} /> {nome}
              {detalhe && <small className={estilo.detalhe}>{detalhe}</small>}
            </span>
            <b className={estilo.valor}>{valor(voce, unidade)}</b>
            <span className={estilo.outros}>
              <span className={estilo.contra}>contra </span>
              {valor(outros, unidade)}
            </span>
            <Regua diferenca={voce - outros} {...{ margem, sinal, maiorEMelhor, ...alcance }} />
            <Selo certeza={certeza} />
          </li>
        ))}
      </ul>
      <VerTabela
        rotulo="Ver as margens em tabela"
        colunas={[coluna, 'Você', contra, 'Diferença, margem de 95%', ...(temDetalhe ? ['Amostra'] : [])]}
        linhas={linhas.map(l => ({
          id: l.id,
          celulas: [
            l.nome,
            valor(l.voce, l.unidade),
            valor(l.outros, l.unidade),
            margemDaDiferenca(l.margem, l.unidade),
            ...(temDetalhe ? [l.detalhe ?? ''] : []),
          ],
        }))}
      />
    </>
  );
}
