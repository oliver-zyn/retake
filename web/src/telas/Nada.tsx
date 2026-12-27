import { Lugares } from '../componentes/Lugares';
import { Pontos } from '../componentes/Pontos';
import { ParaLer } from '../componentes/ParaLer';
import { Titulo } from '../componentes/Titulo';
import type { Relatorio } from '../dados';

export function Nada({ relatorio }: { relatorio: Relatorio }) {
  return (
    <>
      <div className="dentro abertura">
        <Titulo>Nada a consertar</Titulo>
        <p className="lead respiro">{relatorio.resumo}</p>
        <p className="apoio respiro">
          {relatorio.lugares.length > 0
            ? 'Não é elogio: nenhum conselho se separou do acaso. O que vale rever é só o que está em “Lugares para rever”.'
            : 'Não é elogio: nada se separou do acaso o bastante para virar conselho. Jogue mais umas 20 e a gente olha de novo.'}
        </p>
      </div>
      <Pontos titulo="Continue fazendo" pontos={relatorio.manter} />
      <Lugares lugares={relatorio.lugares} />
      <ParaLer relatorio={relatorio} />
    </>
  );
}
