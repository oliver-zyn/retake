import { useEffect, useRef, useState } from 'react';
import { Botao, LinkBotao } from './componentes/Botao';
import { Explicacoes } from './componentes/Explica';
import { Rodape } from './componentes/Rodape';
import { Topo } from './componentes/Topo';
import type { Fonte } from './dados';
import { deQuando, partidas } from './formato';
import { lerRota, navegar, useCaminho } from './rota';
import { Carregando } from './telas/Carregando';
import { Entrada } from './telas/Entrada';
import { ForaDoAr } from './telas/ForaDoAr';
import { Ponto, PontoSumiu } from './telas/Ponto';
import { Poucas } from './telas/Poucas';
import { Relatorio } from './telas/Relatorio';
import { useRetake, type Retake } from './useRetake';

interface Tela {
  titulo: string;
  conteudo: React.ReactNode;
}

export function App({ fonte }: { fonte: Fonte }) {
  const caminho = useCaminho();
  const retake = useRetake(fonte);
  const [apagou, setApagou] = useState(false);
  const { conta, painel, relatorio, perdida, buscaLigada } = retake;
  const rota = lerRota(caminho);
  const situacao = painel?.consulta.situacao;
  const naoEncontrada = situacao === 'naoEncontrado' ? conta : null;
  const naEntrada = rota.tela === 'entrada' || naoEncontrada !== null || (!conta && rota.tela !== 'desconhecida');

  // Sem conta não há o que mostrar: o endereço acompanha a tela de entrada.
  useEffect(() => {
    if (!conta && rota.tela !== 'entrada' && rota.tela !== 'desconhecida') navegar('/', { trocar: true });
  }, [conta, rota.tela]);

  async function apagarTudo() {
    await retake.apagarTudo();
    setApagou(true);
    navegar('/');
  }

  const tela: Tela = naEntrada
    ? {
        titulo: naoEncontrada ? 'Nick não encontrado' : 'O que consertar primeiro',
        conteudo: (
          <Entrada
            key={`${conta} ${naoEncontrada} ${perdida?.conta}`}
            {...{ conta, naoEncontrada, perdida, buscaLigada, apagou }}
            ocupado={retake.ocupado !== null}
            aoAnalisar={nova => {
              setApagou(false);
              return retake.analisar(nova);
            }}
            aoComecar={() => navegar('/relatorio')}
          />
        ),
      }
    : montarTela(rota, retake);

  const principal = useFocoDaTela(caminho, tela.titulo);
  useEffect(() => {
    document.title = `${tela.titulo} | Retake`;
  }, [tela.titulo]);

  const atualizacao = painel && 'atualizacao' in painel.consulta ? painel.consulta.atualizacao : null;
  const parcial = painel?.consulta.situacao === 'buscando' ? painel.consulta.progresso.parcial : null;
  const explicacoes = (relatorio ?? parcial)?.explicacoes;

  return (
    <Explicacoes value={explicacoes ?? []}>
      <a className="pular" href="#conteudo">
        Pular para o conteúdo
      </a>
      {!naEntrada && conta && (
        <Topo {...{ conta, relatorio, atualizacao }} aviso={avisoDoTopo(retake)} aoBuscar={retake.atualizar} />
      )}
      <main id="conteudo" className="branca" ref={principal} tabIndex={-1}>
        {tela.conteudo}
      </main>
      <Rodape
        conta={conta}
        relatorio={naEntrada ? null : relatorio}
        ocupado={retake.ocupado !== null}
        aoApagar={apagarTudo}
      />
    </Explicacoes>
  );
}

function avisoDoTopo({ painel, falhou }: Retake): string | null {
  if (!painel) return falhou ? 'sem conexão com a API' : null;
  const { consulta } = painel;
  if (consulta.situacao === 'buscando') return 'buscando partidas';
  if (consulta.situacao === 'foraDoAr') return 'fonte das partidas fora do ar';
  if (!('atualizacao' in consulta)) return null;
  if (consulta.atualizacao.foraDesde) return 'fonte das partidas fora do ar';
  return consulta.atualizacao.emAndamento ? 'buscando partidas novas' : null;
}

const ABRINDO = 'Abrindo';

function montarTela(rota: ReturnType<typeof lerRota>, retake: Retake): Tela {
  const { painel, relatorio, falhou } = retake;

  if (rota.tela === 'desconhecida') {
    return {
      titulo: 'Página não encontrada',
      conteudo: (
        <>
          <div className="faixa preta abertura">
            <h1>Essa página não existe</h1>
          </div>
          <div className="faixa">
            <LinkBotao tipo="secundario" href="/">
              Ir para o começo
            </LinkBotao>
          </div>
        </>
      ),
    };
  }

  if (!painel) {
    return falhou
      ? {
          titulo: 'Sem resposta',
          conteudo: (
            <ForaDoAr
              desde={null}
              recusa={retake.recusa}
              salvo={null}
              respostas={retake.respostas}
              aoTentar={retake.consultar}
              aoAbrir={retake.abrirRelatorio}
            />
          ),
        }
      : {
          titulo: ABRINDO,
          conteudo: (
            <div className="faixa preta abertura">
              <p className="lead">Abrindo seu relatório…</p>
            </div>
          ),
        };
  }

  const { consulta } = painel;
  const atualizacao = 'atualizacao' in consulta ? consulta.atualizacao : null;

  if (relatorio) {
    if (rota.tela === 'ponto') {
      const ponto = [...relatorio.consertar, ...relatorio.manter].find(p => p.id === rota.id);
      if (!ponto) return { titulo: 'Ponto fora do relatório', conteudo: <PontoSumiu /> };
      return { titulo: ponto.titulo, conteudo: <Ponto key={ponto.id} ponto={ponto} /> };
    }
    const aviso = consulta.situacao !== 'pronta' && <AvisoDeProvisorio retake={retake} />;
    if (relatorio.fase === 'numeros') {
      return {
        titulo: 'Poucas partidas',
        conteudo: (
          <>
            {aviso}
            <Poucas jogadas={relatorio.amostra.partidas} {...{ relatorio, atualizacao }} aoBuscar={retake.atualizar} />
          </>
        ),
      };
    }
    return {
      titulo: relatorio.consertar.length === 0 ? 'Nada a consertar' : 'Relatório',
      conteudo: (
        <>
          {aviso}
          <Relatorio relatorio={relatorio} />
        </>
      ),
    };
  }

  switch (consulta.situacao) {
    case 'buscando':
      return {
        titulo: 'Buscando partidas',
        conteudo: <Carregando progresso={consulta.progresso} semResposta={falhou} aoAbrir={retake.abrirRelatorio} />,
      };
    case 'foraDoAr':
      return {
        titulo: 'API fora do ar',
        conteudo: (
          <ForaDoAr
            desde={consulta.desde}
            salvo={consulta.salvo}
            respostas={retake.respostas}
            aoTentar={retake.consultar}
            aoAbrir={retake.abrirRelatorio}
          />
        ),
      };
    case 'semRelatorio':
      return {
        titulo: 'Poucas partidas',
        conteudo: (
          <Poucas jogadas={consulta.partidas} relatorio={null} atualizacao={atualizacao} aoBuscar={retake.atualizar} />
        ),
      };
    default:
      throw new Error(`Situação sem tela: ${consulta.situacao}`);
  }
}

/** Um relatório aberto antes da hora, ou o salvo, diz o que ele é e como sair dele. */
function AvisoDeProvisorio({ retake: { painel, relatorio, abrirRelatorio } }: { retake: Retake }) {
  if (!painel || !relatorio) return null;
  const { consulta } = painel;
  return (
    <div className="faixa preta abertura">
      <p role="status">
        {consulta.situacao === 'buscando'
          ? `Relatório com ${partidas(relatorio.amostra.partidas)}. A busca continua: ${consulta.progresso.baixadas} de ${consulta.progresso.limite}.`
          : `Relatório salvo${consulta.situacao === 'foraDoAr' && consulta.salvo ? ` ${deQuando(consulta.salvo.em)}` : ''}. A fonte das partidas segue fora do ar.`}
      </p>
      <div className="acoes">
        <Botao tipo="secundario" onClick={() => abrirRelatorio(null)}>
          {consulta.situacao === 'buscando' ? 'Ver a busca' : 'Ver a situação'}
        </Botao>
      </div>
    </div>
  );
}

/** Trocar de tela sem recarregar não move o foco sozinho: leva para o conteúdo ou, ao voltar, para o que abriu. */
function useFocoDaTela(caminho: string, titulo: string) {
  const principal = useRef<HTMLElement>(null);
  const anterior = useRef({ caminho, titulo });

  useEffect(() => {
    const antes = anterior.current;
    anterior.current = { caminho, titulo };
    if (antes.caminho === caminho && antes.titulo === titulo) return;
    // Na primeira abertura quem está no teclado começa pelo topo da página, como em qualquer site.
    if (antes.caminho === caminho && antes.titulo === ABRINDO) return;
    const ativo = document.activeElement;
    // A tela mudou sozinha, como no fim da busca: não tira o foco de quem está em outro lugar.
    if (antes.caminho === caminho && ativo !== document.body) return;
    if (principal.current?.contains(ativo)) return;
    const veioDoPonto = lerRota(antes.caminho);
    const quemAbriu =
      caminho === '/relatorio' && veioDoPonto.tela === 'ponto'
        ? principal.current?.querySelector<HTMLElement>(`[data-ponto="${CSS.escape(veioDoPonto.id)}"]`)
        : null;
    (quemAbriu ?? principal.current)?.focus({ preventScroll: true });
  }, [caminho, titulo]);

  return principal;
}
