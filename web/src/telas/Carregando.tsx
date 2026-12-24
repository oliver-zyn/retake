import { Botao } from '../componentes/Botao';
import { Numeros } from '../componentes/Numeros';
import { Titulo } from '../componentes/Titulo';
import { Trilha } from '../componentes/Trilha';
import type { Progresso, Relatorio } from '../dados';
import { contagem, duracao, partidas } from '../formato';
import estilo from './Carregando.module.css';

const PARA_NUMEROS = 20;
const PARA_CONSELHO = 100;

interface Props {
  progresso: Progresso;
  /** A última consulta ficou sem resposta; a próxima já está marcada. */
  semResposta: boolean;
  aoAbrir: (parcial: Relatorio) => void;
}

export function Carregando({ progresso, semResposta, aoAbrir }: Props) {
  const { baixadas, limite, segundosPorPartida, parcial } = progresso;
  const faltam = PARA_CONSELHO - baixadas;
  const tempo = (n: number) => duracao(n * segundosPorPartida);
  const etapas = [
    { em: PARA_NUMEROS, nome: 'números e primeiros pontos fortes', pronto: 'prontos' },
    { em: PARA_CONSELHO, nome: 'o que consertar primeiro', pronto: 'pronto' },
    { em: limite, nome: 'relatório completo', pronto: 'pronto' },
  ];

  return (
    <>
      <div className="dentro">
        <div className={estilo.conta}>
          <p className={estilo.grande} aria-hidden="true">
            {baixadas}
          </p>
          <div>
            <Titulo menor>
              {faltam > 0
                ? `${faltam === 1 ? 'Falta' : 'Faltam'} ${partidas(faltam)} para os conselhos`
                : 'Já dá para montar os conselhos'}
            </Titulo>
            <p className="lead respiro">
              Baixamos {baixadas} de até {limite}. Conselho com menos de {PARA_CONSELHO} partidas seria chute.{' '}
              {faltam > 0 ? `Faltam ${tempo(faltam)}; para` : 'Para'} as {limite}, {tempo(limite - baixadas)}.
            </p>
          </div>
        </div>
        <Trilha rotulo="Partidas baixadas" valor={baixadas} maximo={limite} />
        <ul className={estilo.etapas}>
          {etapas.map(({ em, nome, pronto }) => (
            <li key={em} style={{ '--em': `${(100 * em) / limite}%` } as React.CSSProperties}>
              <b>{em}</b>
              {nome}
              {baixadas >= em && `: ${pronto}`}
            </li>
          ))}
        </ul>
        <p className="apoio respiro">Pode fechar a página: a busca continua e o relatório fica salvo.</p>
        <p className="apoio" role="status">
          {semResposta && 'O Retake não respondeu agora. Tentamos de novo em alguns segundos.'}
        </p>
        {parcial?.fase === 'completo' && (
          <div className="acoes">
            <Botao onClick={() => aoAbrir(parcial)}>Abrir com {partidas(parcial.amostra.partidas)}</Botao>
          </div>
        )}
      </div>
      {parcial && (
        <Numeros
          titulo="O que já dá para ver"
          nota={`Com as ${parcial.amostra.partidas} partidas mais recentes: ${contagem(parcial.amostra.vitorias, 'vitória', 'vitórias')}, ${contagem(parcial.amostra.rounds, 'round', 'rounds')}. Os números mudam conforme as partidas chegam.`}
          numeros={parcial.numeros}
        />
      )}
    </>
  );
}
