import { BuscarNovas } from '../componentes/BuscarNovas';
import { Pontos } from '../componentes/Pontos';
import { ParaLer } from '../componentes/ParaLer';
import { Titulo } from '../componentes/Titulo';
import { Trilha } from '../componentes/Trilha';
import type { Atualizacao, Relatorio } from '../dados';
import { contagem, partidas } from '../formato';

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

  return (
    <>
      <div className="dentro abertura">
        <Titulo>Ainda não dá para dar conselho</Titulo>
        <p className="lead respiro">
          {jogadas === 0
            ? `Não achamos nenhuma ranked no seu histórico. Conselho pede perto de ${PARA_CONSELHO}: jogue as primeiras e volte aqui.`
            : !atualizacao
              ? `Este relatório tem só ${partidas(jogadas)}, porque a busca não terminou. Conselho pede perto de ${PARA_CONSELHO}.`
              : `Você tem ${jogadas} ranked no histórico, e conselho pede perto de ${PARA_CONSELHO}. Com ${jogadas}, uma semana ruim parece defeito. Jogue mais ${faltam} e volte aqui; ${jogadas === 1 ? 'esta fica guardada' : 'estas ficam guardadas'}.`}
        </p>
        {/* O relatório salvo por uma versão antiga ainda conta no resumo quantas faltam, e no provisório ninguém sabe. */}
        {atualizacao && (
          <p className="apoio respiro">
            {relatorio?.resumo ?? `Com ${PARA_NUMEROS} partidas aparecem os primeiros números.`}
          </p>
        )}
        {atualizacao && <BuscarNovas {...{ jogadas, atualizacao, aoBuscar }} />}
        <Trilha rotulo="Partidas para o primeiro conselho" valor={jogadas} maximo={PARA_CONSELHO} />
        <p className="apoio menor respiro">
          {jogadas} de {PARA_CONSELHO} partidas para o primeiro conselho
        </p>
      </div>
      {relatorio && (
        <>
          <Pontos titulo="O que já aparece" pontos={relatorio.manter} />
          <ParaLer
            relatorio={relatorio}
            nota={`${partidas(jogadas)}, ${contagem(relatorio.amostra.vitorias, 'vitória', 'vitórias')}, ${contagem(relatorio.amostra.rounds, 'round', 'rounds')}.`}
          />
        </>
      )}
    </>
  );
}
