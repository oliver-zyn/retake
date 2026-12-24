import { LinkBotao } from '../componentes/Botao';
import { Fortes } from '../componentes/Fortes';
import { Mapas } from '../componentes/Mapas';
import { Mira } from '../componentes/Mira';
import { Titulo } from '../componentes/Titulo';
import type { Relatorio } from '../dados';

export function Nada({ relatorio }: { relatorio: Relatorio }) {
  return (
    <>
      <div className="dentro abertura">
        <Titulo>Nada a consertar</Titulo>
        <p className="lead respiro">{relatorio.resumo}</p>
        <p className="apoio respiro">
          Não é elogio: nada se separou do acaso o bastante para virar conselho. Jogue mais umas 20 e a gente olha de
          novo.
        </p>
        <div className="acoes">
          <LinkBotao tipo="secundario" href="/evolucao">
            Ver a evolução
          </LinkBotao>
        </div>
      </div>
      <Fortes titulo="Continue fazendo" pontos={relatorio.manter} />
      <Mapas mapas={relatorio.mapas} />
      <Mira mira={relatorio.mira} />
    </>
  );
}
