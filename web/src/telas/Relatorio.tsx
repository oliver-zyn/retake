import { useId } from 'react';
import { LinkBotao } from '../componentes/Botao';
import { Termos, termosNovos } from '../componentes/Explica';
import { Fortes } from '../componentes/Fortes';
import { Grafico } from '../componentes/Grafico';
import { Marca, Selo } from '../componentes/Icones';
import { LinkDaProva } from '../componentes/LinkDaProva';
import { ParaLer } from '../componentes/ParaLer';
import { Plano } from '../componentes/Plano';
import { Secao } from '../componentes/Secao';
import { Titulo } from '../componentes/Titulo';
import type { Ponto, Relatorio as Dados } from '../dados';
import { contagem, elos, inteiro, periodo } from '../formato';
import { caminhoDoPonto } from '../rota';
import estilo from './Relatorio.module.css';

export function Relatorio({ relatorio }: { relatorio: Dados }) {
  const { amostra, resumo, consertar, manter } = relatorio;
  const [primeiro, ...outros] = consertar;
  const termos = termosNovos([...consertar, ...manter]);
  return (
    <>
      <div className={`dentro ${estilo.resumo}`}>
        <p className="lead">{resumo}</p>
        <p className={estilo.amostra}>
          {elos(amostra)}, {contagem(amostra.vitorias, 'vitória', 'vitórias')}
          <br />
          {inteiro(amostra.partidas)} ranked, {contagem(amostra.rounds, 'round', 'rounds')}
          <br />
          {periodo(amostra.de, amostra.ate)}
        </p>
      </div>
      {primeiro && <Ordem ponto={primeiro} termos={termos[primeiro.id]} />}
      {outros.length > 0 && (
        <Secao titulo="Depois disso">
          <ul className={estilo.outros}>
            {outros.map(ponto => (
              <Outro key={ponto.id} ponto={ponto} termos={termos[ponto.id]} />
            ))}
          </ul>
        </Secao>
      )}
      <Fortes titulo="Continue fazendo" pontos={manter} termos={termos} />
      <ParaLer relatorio={relatorio} />
    </>
  );
}

interface PropsDoPonto {
  ponto: Ponto;
  termos: string[] | undefined;
}

function Ordem({ ponto, termos }: PropsDoPonto) {
  const id = useId();
  return (
    <Plano titulo={id} entra>
      <div className={`dentro ${estilo.ordem} ${ponto.grafico ? '' : estilo.semGrafico}`}>
        <div>
          <p className={estilo.rotulo}>{ponto.certeza === 'baixa' ? 'Fique de olho' : 'Conserte primeiro'}</p>
          <Titulo id={id} className={estilo.titulo}>
            {ponto.titulo}
          </Titulo>
          <p className="lead">
            {ponto.frase} {ponto.efeito}
          </p>
          <div className="acoes">
            <LinkBotao tipo="sobreVermelho" href={caminhoDoPonto(ponto.id)}>
              {ponto.treino ? 'Ver a prova e o treino' : 'Ver a prova'}
            </LinkBotao>
            <Selo certeza={ponto.certeza} porque={ponto.porQueNaoMais} />
          </div>
          <Termos ids={termos} />
        </div>
        {ponto.grafico && <Grafico grafico={ponto.grafico} modo="resumo" sobreVermelho />}
      </div>
    </Plano>
  );
}

function Outro({ ponto, termos }: PropsDoPonto) {
  return (
    <li>
      <h3>
        <Marca sinal={ponto.sinal} /> {ponto.titulo}
      </h3>
      <p>
        {ponto.frase} {ponto.efeito}
      </p>
      <div className={estilo.pe}>
        <Selo certeza={ponto.certeza} porque={ponto.porQueNaoMais} />
        <LinkDaProva ponto={ponto} />
      </div>
      <Termos ids={termos} />
    </li>
  );
}
