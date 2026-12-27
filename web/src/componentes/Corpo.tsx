import type { Relatorio } from '../dados';
import { Lugares } from './Lugares';
import { ParaLer } from './ParaLer';
import { Pontos } from './Pontos';
import { Sessao } from './Sessao';
import estilo from './Corpo.module.css';

interface Props {
  relatorio: Relatorio;
  /** O que a tela tem a dizer, ao lado da última sessão. No celular, antes dela. */
  children: React.ReactNode;
  tituloDoManter?: string;
}

/** O relatório inteiro, igual com conselho, sem defeito ou ainda com poucas partidas: só a abertura muda. */
export function Corpo({ relatorio, children, tituloDoManter = 'Continue assim' }: Props) {
  const { consertar, manter, lugares, ultimaSessao } = relatorio;
  const outros = consertar.slice(1);
  return (
    <>
      <div className={`faixa preta abertura ${estilo.abertura}`}>
        <div className={estilo.chamada}>{children}</div>
        <Sessao sessao={ultimaSessao} />
      </div>
      {outros.length + manter.length > 0 && (
        <div className={`faixa ${outros.length > 0 && manter.length > 0 ? estilo.pontos : ''}`}>
          <Pontos titulo="Depois, olhe" pontos={outros} marcado />
          <Pontos titulo={tituloDoManter} pontos={manter} />
        </div>
      )}
      <Lugares lugares={lugares} />
      <ParaLer relatorio={relatorio} />
    </>
  );
}
