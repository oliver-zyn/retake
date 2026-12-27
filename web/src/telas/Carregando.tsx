import { Botao } from '../componentes/Botao';
import { Numeros } from '../componentes/Numeros';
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
  const semConselho = baixadas < PARA_CONSELHO;
  const tempo = (n: number) => (segundosPorPartida === null ? null : duracao(n * segundosPorPartida));
  // Com todas baixadas, a busca ainda pode reler o começo do histórico: não há conta por partida que diga quanto
  const ateTudo = baixadas < limite ? tempo(limite - baixadas) : null;
  const ateConselho = tempo(PARA_CONSELHO - baixadas)?.replace('uns', 'cerca de');
  const prazo = semConselho
    ? ` Os conselhos aparecem a partir de ${PARA_CONSELHO} partidas${ateTudo ? `, em ${ateConselho}; as ${limite} levam ${ateTudo}` : ''}.`
    : ateTudo && ` As ${limite} levam ${ateTudo}.`;
  const jaBaixadas =
    baixadas === 0
      ? `Estamos buscando as suas ranked mais recentes, até ${limite}.`
      : baixadas === 1
        ? `Já baixamos 1 ranked, a sua mais recente, de até ${limite}.`
        : `Já baixamos ${baixadas} das suas ranked mais recentes, de até ${limite}.`;
  const etapas = [
    { em: PARA_NUMEROS, nome: 'primeiros números', pronto: 'prontos' },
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
            <h1>{semConselho ? 'Baixando suas partidas' : 'Já dá para montar os conselhos'}</h1>
            <p className="lead respiro">
              {jaBaixadas} <strong>Por enquanto, você não precisa fazer nada. Pode fechar a página:</strong> a busca
              continua, e o relatório fica salvo.
              {prazo}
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
        <p className="apoio respiro" role="status">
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
          nota={
            <p className="apoio respiro">
              Com as {parcial.amostra.partidas} partidas mais recentes:{' '}
              {contagem(parcial.amostra.vitorias, 'vitória', 'vitórias')},{' '}
              {contagem(parcial.amostra.rounds, 'round', 'rounds')}. Os números mudam conforme as partidas chegam.
            </p>
          }
          numeros={parcial.numeros}
        />
      )}
    </>
  );
}
