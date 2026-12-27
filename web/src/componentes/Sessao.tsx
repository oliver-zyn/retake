import type { PartidaDaSessao, UltimaSessao } from '../dados';
import { dia } from '../formato';
import { Rosto } from './Rosto';
import { larguraDe, Tracos } from './Tracos';
import estilo from './Sessao.module.css';

const RESULTADO = { vitoria: 'vitória', derrota: 'derrota', empate: 'empate' };

/** Daqui para cima as linhas encolhem, para a sessão não passar da primeira tela. */
const CABEM_GRANDES = 4;

const PARA_GANHAR = 13;

/** Ninguém chegou aos rounds da vitória e não é empate: um dos times se rendeu. */
const acabouEmRendicao = ({ resultado, ganhos, perdidos }: PartidaDaSessao) =>
  resultado !== 'empate' && Math.max(ganhos, perdidos) < PARA_GANHAR;

/** O que o placar sozinho não diz: quem se rende perde também empatado ou na frente. */
function notaDe(partida: PartidaDaSessao): string | null {
  const { resultado, ganhos, perdidos } = partida;
  if (resultado === 'empate') return 'empate';
  if (!acabouEmRendicao(partida)) return null;
  const placarDiz = resultado === 'vitoria' ? ganhos > perdidos : ganhos < perdidos;
  return placarDiz ? 'rendição' : `${RESULTADO[resultado]} por rendição`;
}

/** As ranked da última vez em que ele jogou, com quem ganhou cada round. */
export function Sessao({ sessao: { em, partidas } }: { sessao: UltimaSessao }) {
  const largura = Math.max(...partidas.map(p => larguraDe(p.rounds)));
  return (
    <section
      className={`${estilo.sessao} ${partidas.length > CABEM_GRANDES ? estilo.muitas : ''}`}
      aria-label="Última sessão"
    >
      <h2>
        Última sessão <small>{dia(em)}</small>
      </h2>
      <ol>
        {partidas.map((partida, i) => (
          // A posição é a identidade: a mesma dupla de mapa e agente pode se repetir
          // oxlint-disable-next-line react/no-array-index-key
          <li key={i}>
            <Partida partida={partida} ordem={i + 1} largura={largura} />
          </li>
        ))}
      </ol>
    </section>
  );
}

function Partida({ partida, ordem, largura }: { partida: PartidaDaSessao; ordem: number; largura: number }) {
  const { mapa, agente, resultado, ganhos, perdidos, rounds } = partida;
  const rendicao = acabouEmRendicao(partida);
  return (
    <>
      <p className="so-leitor">
        {[mapa, agente, `${RESULTADO[resultado]} por ${ganhos} a ${perdidos}`, rendicao && 'com rendição']
          .filter(Boolean)
          .join(', ')}
      </p>
      <div className={estilo.partida} aria-hidden="true">
        <span className={estilo.ordem}>{ordem}ª</span>
        <Rosto agente={agente} className={estilo.rosto} />
        <span className={estilo.nome}>
          <b>{mapa}</b> <span>{[agente, notaDe(partida)].filter(Boolean).join(', ')}</span>
        </span>
        <span className={estilo.placar}>
          {ganhos}
          <i>-</i>
          {perdidos}
        </span>
        <Tracos rounds={rounds} largura={largura} className={estilo.tracos} />
      </div>
    </>
  );
}
