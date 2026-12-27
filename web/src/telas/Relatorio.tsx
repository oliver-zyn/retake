import { useId } from 'react';
import { LinkBotao } from '../componentes/Botao';
import { Termos, termosNovos } from '../componentes/Explica';
import { Grafico } from '../componentes/Grafico';
import { Selo } from '../componentes/Icones';
import { Lugares } from '../componentes/Lugares';
import { ParaLer } from '../componentes/ParaLer';
import { Plano } from '../componentes/Plano';
import { Pontos } from '../componentes/Pontos';
import { Titulo } from '../componentes/Titulo';
import type { Ponto, Relatorio as Dados } from '../dados';
import { contagem, elos, inteiro, periodo } from '../formato';
import { caminhoDoPonto } from '../rota';
import estilo from './Relatorio.module.css';

export function Relatorio({ relatorio }: { relatorio: Dados }) {
  const { amostra, consertar, manter } = relatorio;
  const [primeiro, ...outros] = consertar;
  const termos = termosNovos([...consertar, ...manter]);
  return (
    <>
      <p className={`dentro ${estilo.amostra}`}>
        {elos(amostra)}. {inteiro(amostra.partidas)} ranked, {contagem(amostra.vitorias, 'vitória', 'vitórias')},{' '}
        {periodo(amostra.de, amostra.ate)}.
      </p>
      {primeiro && <Ordem ponto={primeiro} termos={termos[primeiro.id]} />}
      <Pontos titulo="Depois disso" pontos={outros} termos={termos} />
      <Pontos titulo="Continue fazendo" pontos={manter} termos={termos} />
      <Lugares lugares={relatorio.lugares} />
      <ParaLer relatorio={relatorio} />
    </>
  );
}

function Ordem({ ponto, termos }: { ponto: Ponto; termos: string[] | undefined }) {
  const id = useId();
  return (
    <Plano titulo={id} entra>
      <div className={`dentro ${estilo.ordem} ${ponto.grafico ? '' : estilo.semGrafico}`}>
        <div>
          <p className={estilo.rotulo}>{ponto.certeza === 'baixa' ? 'Fique de olho' : 'Conserte primeiro'}</p>
          <Titulo id={id} className={estilo.titulo}>
            {ponto.titulo}
          </Titulo>
          <p className="lead">{ponto.frase}</p>
          <p className={estilo.custo}>{ponto.efeito}</p>
          {ponto.treino && (
            <div className={estilo.treino}>
              <h3>Treino: {ponto.treino.titulo}</h3>
              <p>{ponto.treino.curta}</p>
            </div>
          )}
          <div className="acoes">
            <LinkBotao tipo="sobreVermelho" href={caminhoDoPonto(ponto.id)}>
              Ver a prova
            </LinkBotao>
            <Selo certeza={ponto.certeza} porque={ponto.porQueNaoMais} />
          </div>
          <Termos ids={termos} />
        </div>
        {ponto.grafico && <Grafico grafico={ponto.grafico} modo="resumo" sinal={ponto.sinal} sobreVermelho />}
      </div>
    </Plano>
  );
}
