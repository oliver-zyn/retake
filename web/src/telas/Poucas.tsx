import { useState } from 'react';
import { Botao } from '../componentes/Botao';
import { Fortes } from '../componentes/Fortes';
import { Mapas } from '../componentes/Mapas';
import { Mira } from '../componentes/Mira';
import { Numeros } from '../componentes/Numeros';
import { Titulo } from '../componentes/Titulo';
import { Trilha } from '../componentes/Trilha';
import type { Relatorio } from '../dados';
import { contagem, partidas } from '../formato';

const PARA_CONSELHO = 100;
const PARA_NUMEROS = 20;

interface Props {
  jogadas: number;
  /** Nulo com menos de 20 partidas. */
  relatorio: Relatorio | null;
  /** Falso quando não deu para consultar as partidas. */
  aoBuscar: () => Promise<boolean>;
}

export function Poucas({ jogadas, relatorio, aoBuscar }: Props) {
  const [busca, setBusca] = useState<'nenhuma' | 'buscando' | 'feita' | 'falhou'>('nenhuma');
  const faltam = relatorio?.faltamParaConselhos ?? PARA_CONSELHO - jogadas;

  async function buscar() {
    setBusca('buscando');
    setBusca((await aoBuscar()) ? 'feita' : 'falhou');
  }

  return (
    <>
      <div className="dentro abertura">
        <Titulo>Ainda não dá para dar conselho</Titulo>
        <p className="lead respiro">
          {jogadas === 0
            ? `Não achamos nenhuma ranked no seu histórico. Conselho pede perto de ${PARA_CONSELHO}: jogue as primeiras e volte aqui.`
            : `Você tem ${jogadas} ranked no histórico, e conselho pede perto de ${PARA_CONSELHO}. Com ${jogadas}, uma semana ruim parece defeito. ${faltam === 1 ? 'Falta' : 'Faltam'} ${partidas(faltam)}; estas ficam guardadas.`}
        </p>
        <p className="apoio respiro">
          {relatorio?.resumo ?? `Com ${PARA_NUMEROS} partidas aparecem os primeiros números.`}
        </p>
        <div className="acoes">
          <Botao disabled={busca === 'buscando'} onClick={() => void buscar()}>
            Buscar partidas novas
          </Botao>
          <p role="status">
            {busca === 'feita' && `Busca feita: ${partidas(jogadas)} no histórico.`}
            {busca === 'falhou' && 'Não deu para buscar agora. Tente de novo.'}
          </p>
        </div>
        <Trilha rotulo="Partidas para o primeiro conselho" valor={jogadas} maximo={PARA_CONSELHO} />
        <p className="apoio menor respiro">
          {jogadas} de {PARA_CONSELHO} partidas para o primeiro conselho
        </p>
      </div>
      {relatorio && (
        <>
          <Fortes titulo="O que já aparece" pontos={relatorio.manter} />
          <Mapas mapas={relatorio.mapas} />
          <Mira mira={relatorio.mira} />
          <Numeros
            titulo="Números principais"
            nota={`${partidas(jogadas)}, ${contagem(relatorio.amostra.vitorias, 'vitória', 'vitórias')}, ${contagem(relatorio.amostra.rounds, 'round', 'rounds')}. Onde a faixa encosta no traço, ainda não dá para afirmar nada.`}
            numeros={relatorio.numeros}
          />
        </>
      )}
    </>
  );
}
