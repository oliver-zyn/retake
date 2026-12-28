import { BuscarNovas } from '../componentes/BuscarNovas';
import { Corpo } from '../componentes/Corpo';
import { Trilha } from '../componentes/Trilha';
import type { Atualizacao, Relatorio } from '../dados';
import { partidas } from '../formato';
import estilo from './Poucas.module.css';

const PARA_CONSELHO = 100;
const PARA_NUMEROS = 20;

interface Props {
  jogadas: number;
  /** Nulo com menos de 20 partidas. */
  relatorio: Relatorio | null;
  /** Nula num relatório provisório: a busca ainda não acabou. */
  atualizacao: Atualizacao | null;
  aoBuscar: () => Promise<string | null>;
}

export function Poucas({ jogadas, relatorio, atualizacao, aoBuscar }: Props) {
  const faltam = relatorio?.faltamParaConselhos ?? PARA_CONSELHO - jogadas;

  const dizer = (
    <>
      <h1>Ainda não dá para dar conselho</h1>
      <p>
        {jogadas === 0
          ? `Não achamos nenhuma ranked no seu histórico. Conselho pede perto de ${PARA_CONSELHO}: jogue as primeiras e volte aqui.`
          : !atualizacao
            ? `Este relatório tem só ${partidas(jogadas)}, porque a busca não terminou. Conselho pede perto de ${PARA_CONSELHO}.`
            : `Você tem ${jogadas} ranked no histórico, e conselho pede perto de ${PARA_CONSELHO}. Com ${jogadas}, uma semana ruim parece defeito. Jogue mais ${faltam} e volte aqui; ${jogadas === 1 ? 'esta fica guardada' : 'estas ficam guardadas'}.`}
      </p>
      {/* No provisório ninguém sabe ainda quantas partidas há. */}
      {atualizacao && (
        <p className="apoio">{relatorio?.resumo ?? `Com ${PARA_NUMEROS} partidas aparecem os primeiros números.`}</p>
      )}
    </>
  );
  const fazer = (
    <>
      {atualizacao && <BuscarNovas {...{ jogadas, atualizacao, aoBuscar }} />}
      <Trilha rotulo="Partidas para o primeiro conselho" valor={jogadas} maximo={PARA_CONSELHO} />
      <p className="apoio menor respiro">
        {jogadas} de {PARA_CONSELHO} partidas para o primeiro conselho
      </p>
    </>
  );

  if (!relatorio) {
    return (
      <>
        <div className={`faixa preta abertura ${estilo.sozinha}`}>{dizer}</div>
        <div className="faixa">{fazer}</div>
      </>
    );
  }
  return (
    <Corpo relatorio={relatorio} tituloDoManter="O que já aparece">
      {dizer}
      {fazer}
    </Corpo>
  );
}
