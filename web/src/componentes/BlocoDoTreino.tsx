import { useEffect, useRef, useState } from 'react';
import type { Evolucao, Ponto } from '../dados';
import { Link } from '../rota';
import { Botao, LinkBotao } from './Botao';
import { Plano } from './Plano';
import { RecomecarContagem } from './RecomecarContagem';
import estilo from './BlocoDoTreino.module.css';

interface PropsDoTreino {
  ponto: Ponto;
  meta: Evolucao | null;
  aoAssumir: () => Promise<void>;
  aoDesfazer: () => Promise<void>;
}

/** Na página da prova: o que treinar, a meta e o botão de assumir. */
export function TreinoEMeta({ ponto, meta, aoAssumir, aoDesfazer }: PropsDoTreino) {
  if (!ponto.treino && !ponto.meta) return null;
  return (
    <Plano className={estilo.bloco}>
      <div className={`dentro ${estilo.dentro}`}>
        {ponto.treino && <Item rotulo="Treino" {...ponto.treino} />}
        {ponto.meta && <Item rotulo="Meta" titulo={ponto.meta.titulo} frase={ponto.meta.frase} />}
        {ponto.meta && <AssumirMeta {...{ ponto, meta, aoAssumir, aoDesfazer }} />}
      </div>
    </Plano>
  );
}

/** Na página de evolução: só o lembrete do que fazer. */
export function ProximoTreino({ ponto }: { ponto: Ponto }) {
  if (!ponto.treino) return null;
  return (
    <Plano className={estilo.bloco}>
      <div className={`dentro ${estilo.dentro}`}>
        <Item rotulo="Na próxima sessão" {...ponto.treino} />
        <div className={`acoes ${estilo.noFim}`}>
          <LinkBotao tipo="sobreVermelho" href={`/ponto/${encodeURIComponent(ponto.id)}`}>
            Rever a prova
          </LinkBotao>
        </div>
      </div>
    </Plano>
  );
}

function Item({ rotulo, titulo, frase }: { rotulo: string; titulo: string; frase: string }) {
  return (
    <div>
      <p className={estilo.rotulo}>{rotulo}</p>
      <h2>{titulo}</h2>
      <p className="lead">{frase}</p>
    </div>
  );
}

function AssumirMeta({ ponto, meta, aoAssumir, aoDesfazer }: PropsDoTreino) {
  const [envio, setEnvio] = useState<'parado' | 'enviando' | 'falhou'>('parado');
  const area = useRef<HTMLDivElement>(null);
  const agiu = useRef(false);
  const assumida = meta?.pontoId === ponto.id;

  // O controle clicado sai da tela; sem isto o foco do teclado voltaria para o começo da página.
  useEffect(() => {
    if (agiu.current) area.current?.querySelector<HTMLElement>('a, button')?.focus();
    agiu.current = false;
  }, [assumida]);

  async function enviar(acao: () => Promise<void>) {
    if (envio === 'enviando') return;
    setEnvio('enviando');
    agiu.current = true;
    try {
      await acao();
      setEnvio('parado');
    } catch {
      agiu.current = false;
      setEnvio('falhou');
    }
  }

  /** O botão sai da tela com a contagem antiga: o foco vai para o link, que fica. */
  async function recomecar() {
    await aoAssumir();
    area.current?.querySelector('a')?.focus();
  }

  return (
    <div ref={area} className={`acoes ${estilo.linhaInteira}`}>
      {!assumida && (
        <Botao tipo="sobreVermelho" aria-disabled={envio === 'enviando'} onClick={() => void enviar(aoAssumir)}>
          Assumir a meta
        </Botao>
      )}
      <div role="status">
        {assumida && (
          <p className={estilo.meta}>
            {meta.situacao === 'poucas' ? (
              <>
                <b>Meta assumida.</b> Vale a partir da próxima sessão.
              </>
            ) : (
              <b>{meta.situacao === 'bateu' ? 'Meta batida.' : 'Meta não batida.'}</b>
            )}{' '}
            <Link href="/evolucao">Acompanhar em Evolução</Link>
            <button type="button" onClick={() => void enviar(aoDesfazer)}>
              Desfazer
            </button>
          </p>
        )}
        {!assumida && meta && <p>Troca a meta atual, “{meta.titulo}”. É uma por vez.</p>}
        {envio === 'falhou' && <p>Não deu para salvar. Tente de novo.</p>}
      </div>
      {assumida && meta.situacao !== 'poucas' && <RecomecarContagem tipo="sobreVermelho" aoRecomecar={recomecar} />}
    </div>
  );
}
