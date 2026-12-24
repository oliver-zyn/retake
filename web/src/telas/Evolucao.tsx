import { useRef } from 'react';
import { ProximoTreino } from '../componentes/BlocoDoTreino';
import { LinkBotao } from '../componentes/Botao';
import { Marca } from '../componentes/Icones';
import { RecomecarContagem } from '../componentes/RecomecarContagem';
import { Sessoes } from '../componentes/Sessoes';
import { Titulo } from '../componentes/Titulo';
import type { Evolucao as Dados, Relatorio } from '../dados';
import { alvo, valor } from '../formato';
import { caminhoDoPonto } from '../rota';
import estilo from './Evolucao.module.css';

interface Props {
  evolucao: Dados;
  relatorio: Relatorio | null;
  aoRecomecar: () => Promise<void>;
}

export function Evolucao({ evolucao, relatorio, aoRecomecar }: Props) {
  const { titulo, frase, unidade, alvo: meta, janela, rotuloJanela, media, depois, situacao, pontoId } = evolucao;
  // O ponto pode já ter saído do relatório: é o que se espera de uma meta batida.
  const ponto = relatorio?.consertar.find(p => p.id === pontoId) ?? null;
  const resumo = useRef<HTMLParagraphElement>(null);

  /** O botão sai da tela com a contagem antiga: o foco vai para a frase, que diz o que vale agora. */
  async function recomecar() {
    await aoRecomecar();
    resumo.current?.focus();
  }

  const faltam = Math.max(0, janela - depois.length);

  return (
    <>
      <div className="dentro abertura">
        <Titulo menor>{titulo}</Titulo>
        <p ref={resumo} tabIndex={-1} className="lead respiro">
          {frase}
        </p>
        <div className={estilo.placares}>
          {media !== null && (
            <p>
              <span className="numerao">{valor(media, unidade)}</span>
              média com a meta; a meta é {alvo(meta, unidade)}
            </p>
          )}
          <p>
            <span className="numerao">
              {depois.length}/{janela}
            </span>
            {rotuloJanela}
            {situacao === 'poucas' && `; ${faltam === 1 ? 'falta' : 'faltam'} ${faltam} para o veredito`}
          </p>
          {situacao !== 'poucas' && (
            <p className={estilo.veredito}>
              <Marca sinal={situacao === 'bateu' ? 'forte' : 'fraco'} decorativa />
              {situacao === 'bateu' ? 'Meta batida' : 'Meta não batida'}
            </p>
          )}
        </div>
        {situacao !== 'poucas' && ponto?.meta && (
          <div className="acoes">
            <RecomecarContagem tipo="secundario" aoRecomecar={recomecar} />
          </div>
        )}
      </div>
      {depois.length + evolucao.antes.length > 0 && (
        <section className={`dentro ${estilo.grafico}`} aria-label="Medida por medida">
          <Sessoes evolucao={evolucao} />
        </section>
      )}
      {ponto && <ProximoTreino ponto={ponto} />}
    </>
  );
}

export function SemMeta({ relatorio }: { relatorio: Relatorio | null }) {
  const comMeta = relatorio?.consertar.find(p => p.meta);
  return (
    <div className="dentro abertura">
      <Titulo>Nenhuma meta ainda</Titulo>
      <p className="lead respiro">
        {comMeta
          ? 'Assuma a meta de um ponto do relatório e acompanhe aqui, sessão por sessão, se ela está dando certo.'
          : 'Quando houver um ponto a consertar, assuma a meta dele e acompanhe aqui se ela está dando certo.'}
      </p>
      <div className="acoes">
        {comMeta ? (
          <LinkBotao href={caminhoDoPonto(comMeta.id)}>Ver o primeiro ponto</LinkBotao>
        ) : (
          <LinkBotao tipo="secundario" href="/relatorio">
            Ver o relatório
          </LinkBotao>
        )}
      </div>
    </div>
  );
}
