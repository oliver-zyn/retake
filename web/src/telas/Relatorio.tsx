import { useId } from 'react';
import { LinkBotao } from '../componentes/Botao';
import { Fortes } from '../componentes/Fortes';
import { Grafico } from '../componentes/Grafico';
import { Marca, nomeDaCerteza, Selo } from '../componentes/Icones';
import { LinkDaProva } from '../componentes/LinkDaProva';
import { Mapas } from '../componentes/Mapas';
import { Mira } from '../componentes/Mira';
import { Numeros } from '../componentes/Numeros';
import { Plano } from '../componentes/Plano';
import { Secao } from '../componentes/Secao';
import { Titulo } from '../componentes/Titulo';
import type { Ponto, Relatorio as Dados } from '../dados';
import { contagem, elos, inteiro, periodo } from '../formato';
import { caminhoDoPonto } from '../rota';
import estilo from './Relatorio.module.css';

export function Relatorio({ relatorio }: { relatorio: Dados }) {
  const { amostra, resumo, consertar, manter, numeros, mira, mapas } = relatorio;
  const [primeiro, ...outros] = consertar;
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
      {primeiro && <Ordem ponto={primeiro} />}
      {outros.length > 0 && (
        <Secao titulo="Depois disso">
          <ul className={estilo.outros}>
            {outros.map(ponto => (
              <Outro key={ponto.id} ponto={ponto} />
            ))}
          </ul>
        </Secao>
      )}
      <Fortes titulo="Continue fazendo" pontos={manter} />
      <Mapas mapas={mapas} />
      <Mira mira={mira} />
      <Numeros titulo="Números principais" numeros={numeros} />
    </>
  );
}

function Ordem({ ponto }: { ponto: Ponto }) {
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
            <Selo certeza={ponto.certeza} />
          </div>
        </div>
        {ponto.grafico && <Grafico grafico={ponto.grafico} modo="resumo" sobreVermelho />}
      </div>
    </Plano>
  );
}

function Outro({ ponto }: { ponto: Ponto }) {
  return (
    <li>
      <h3>
        <Marca sinal={ponto.sinal} /> {ponto.titulo}
      </h3>
      <p>
        {ponto.frase} {ponto.efeito}
      </p>
      <div className={estilo.pe}>
        <Selo certeza={ponto.certeza} />
        <LinkDaProva ponto={ponto} />
      </div>
      {ponto.porQueNaoMais && (
        <details>
          <summary>
            {ponto.certeza === 'baixa'
              ? 'Por que não é um defeito claro'
              : `Por que só ${nomeDaCerteza(ponto.certeza)}`}
          </summary>
          <p className="apoio">{ponto.porQueNaoMais}</p>
        </details>
      )}
    </li>
  );
}
