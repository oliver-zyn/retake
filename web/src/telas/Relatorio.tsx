import { Corpo } from '../componentes/Corpo';
import { AbrePonto, SEM_CERTEZA } from '../componentes/Pontos';
import type { Ponto, Relatorio as Dados } from '../dados';
import estilo from './Relatorio.module.css';

export function Relatorio({ relatorio }: { relatorio: Dados }) {
  const [primeiro] = relatorio.consertar;
  return (
    <Corpo relatorio={relatorio}>{primeiro ? <Conselho ponto={primeiro} /> : <Nada relatorio={relatorio} />}</Corpo>
  );
}

function Conselho({ ponto }: { ponto: Ponto }) {
  return (
    <>
      <h1>
        <AbrePonto ponto={ponto} />
      </h1>
      <p>
        {ponto.curta}
        {ponto.certeza === 'baixa' && ` ${SEM_CERTEZA}`}
      </p>
      {ponto.treino && (
        <p className={estilo.treino}>
          <b>{ponto.treino.titulo}.</b> {ponto.treino.curta}
        </p>
      )}
    </>
  );
}

function Nada({ relatorio: { resumo, lugares } }: { relatorio: Dados }) {
  return (
    <>
      <h1>Nada a consertar</h1>
      <p>{resumo}</p>
      <p className="apoio">
        {lugares.length > 0
          ? `Não é elogio: nenhum conselho se separou do acaso. O que vale rever ${lugares.length > 1 ? 'são só os lugares' : 'é só o lugar'} do mapa, mais abaixo.`
          : 'Não é elogio: nada se separou do acaso o bastante para virar conselho. Jogue mais umas 20 e a gente olha de novo.'}
      </p>
    </>
  );
}
