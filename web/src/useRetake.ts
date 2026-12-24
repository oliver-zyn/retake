import { useCallback, useEffect, useMemo, useRef, useState } from 'react';
import { Recusada, type Conta, type Fonte, type Painel, type Ponto, type Relatorio } from './dados';

export interface Retake {
  conta: Conta | null;
  /** Nulo enquanto a primeira resposta não chega. */
  painel: Painel | null;
  /** O pedido não teve resposta. Diferente de foraDoAr, em que o Retake respondeu e a fonte das partidas não. */
  falhou: boolean;
  /** O que o servidor disse ao recusar a última consulta. Nulo também quando ele nem respondeu. */
  recusa: string | null;
  /** O servidor não tem mais os dados desta conta para este navegador: só autorizando de novo. */
  perdida: { conta: Conta; mensagem: string } | null;
  /** Falso quando o servidor avisa que não tem como buscar partidas. */
  buscaLigada: boolean;
  /** O relatório a mostrar: o pronto ou, a pedido, o parcial ou o salvo. */
  relatorio: Relatorio | null;
  analisar(conta: Conta): Promise<Painel>;
  /** Quantas consultas já terminaram, com ou sem resposta. A próxima automática conta a partir da última. */
  respostas: number;
  /** Enquanto uma destas não termina, a outra espera: apagar no meio de um envio deixaria dados para trás. */
  ocupado: 'analisando' | 'apagando' | null;
  /** Falso quando não deu para consultar as partidas. */
  consultar(): Promise<boolean>;
  /** Pede partidas novas. Devolve por que não deu, ou nulo quando deu. */
  atualizar(): Promise<string | null>;
  /** Nulo fecha o parcial ou o salvo e volta para a busca ou para o aviso de fora do ar. */
  abrirRelatorio(relatorio: Relatorio | null): void;
  assumirMeta(pontoId: string): Promise<void>;
  desfazerMeta(): Promise<void>;
  apagarTudo(): Promise<void>;
}

const ESPERA_MINIMA = 2000;
const ESPERA_MAXIMA = 5000;
/** De quanto em quanto tempo se tenta de novo quando a fonte das partidas, ou o Retake, está fora. */
export const SEGUNDOS_ATE_TENTAR = 45;

export function useRetake(fonte: Fonte): Retake {
  const [conta, setConta] = useState(() => fonte.contaSalva());
  const [painel, setPainel] = useState<Painel | null>(null);
  const [falhou, setFalhou] = useState(false);
  const [recusa, setRecusa] = useState<string | null>(null);
  const [perdida, setPerdida] = useState<Retake['perdida']>(null);
  const [buscaLigada, setBuscaLigada] = useState(true);
  const [respostas, setRespostas] = useState(0);
  const [ocupado, setOcupado] = useState<Retake['ocupado']>(null);
  const [aberto, setAberto] = useState<Relatorio | null>(null);
  // Uma resposta pedida antes da última ação não vale mais: ela traria de volta a meta desfeita ou a conta apagada.
  const pedido = useRef(0);

  /** Trata a resposta de que não há mais nada desta conta. */
  const perdeu = useCallback(
    (erro: unknown) => {
      if (!(erro instanceof Recusada) || erro.motivo !== 'semAutorizacao') return false;
      pedido.current++;
      if (conta) setPerdida({ conta, mensagem: erro.message });
      setConta(null);
      setPainel(null);
      setAberto(null);
      setFalhou(false);
      return true;
    },
    [conta],
  );

  useEffect(() => {
    // Sem resposta, vale tentar: o envio diz o que houve.
    fonte.buscaLigada().then(setBuscaLigada, () => {});
  }, [fonte]);

  const consultar = useCallback(async () => {
    const este = ++pedido.current;
    try {
      const novo = await fonte.consultar();
      if (este !== pedido.current) return true;
      setPainel(novo);
      setFalhou(false);
      return novo.consulta.situacao !== 'foraDoAr';
    } catch (erro) {
      if (este !== pedido.current || perdeu(erro)) return false;
      setFalhou(true);
      setRecusa(erro instanceof Recusada ? erro.message : null);
      return false;
    } finally {
      setRespostas(n => n + 1);
    }
  }, [fonte, perdeu]);

  useEffect(() => {
    // oxlint-disable-next-line react/set-state-in-effect -- só muda o estado quando a resposta chega
    if (conta && !painel) void consultar();
  }, [conta, painel, consultar]);

  const espera = esperaAteConsultar(painel, falhou);
  useEffect(() => {
    if (espera === null) return;
    const id = setTimeout(() => void consultar(), espera);
    return () => clearTimeout(id);
    // Conta as respostas para a busca seguir também depois de uma que falhou ou foi descartada.
  }, [espera, respostas, consultar]);

  async function analisar(nova: Conta) {
    setOcupado('analisando');
    try {
      const resposta = await fonte.analisar(nova);
      if (resposta.consulta.situacao === 'naoEncontrado') return resposta;
      pedido.current++;
      setPainel(resposta);
      setConta(nova);
      setPerdida(null);
      setAberto(null);
      setFalhou(false);
      return resposta;
    } finally {
      setOcupado(null);
    }
  }

  async function atualizar() {
    try {
      const novo = await fonte.atualizar();
      pedido.current++;
      setPainel(novo);
      return null;
    } catch (erro) {
      if (perdeu(erro)) return null;
      return erro instanceof Recusada ? erro.message : 'Não deu para buscar agora. Tente de novo.';
    }
  }

  async function assumirMeta(pontoId: string) {
    const meta = await fonte.assumirMeta(pontoId).catch(relancar);
    pedido.current++;
    setPainel(atual => atual && { ...atual, meta });
  }

  async function desfazerMeta() {
    await fonte.desfazerMeta().catch(relancar);
    pedido.current++;
    setPainel(atual => atual && { ...atual, meta: null });
  }

  function relancar(erro: unknown): never {
    perdeu(erro);
    throw erro;
  }

  async function apagarTudo() {
    setOcupado('apagando');
    try {
      await fonte.apagarTudo();
      pedido.current++;
      setConta(null);
      setPerdida(null);
      setPainel(null);
      setAberto(null);
      setFalhou(false);
    } finally {
      setOcupado(null);
    }
  }

  const consulta = painel?.consulta;
  const recebido = consulta?.situacao === 'pronta' ? consulta.relatorio : aberto;
  const relatorio = useMemo(() => recebido && semGraficoVazio(recebido), [recebido]);
  return {
    conta,
    painel,
    falhou,
    recusa,
    perdida,
    buscaLigada,
    relatorio,
    respostas,
    ocupado,
    analisar,
    consultar,
    atualizar,
    abrirRelatorio: setAberto,
    assumirMeta,
    desfazerMeta,
    apagarTudo,
  };
}

/** Milissegundos até a próxima consulta automática, ou nulo quando não há o que esperar. */
function esperaAteConsultar(painel: Painel | null, falhou: boolean): number | null {
  const consulta = painel?.consulta;
  if (consulta?.situacao === 'buscando') {
    return Math.min(ESPERA_MAXIMA, Math.max(ESPERA_MINIMA, consulta.progresso.segundosPorPartida * 1000));
  }
  const atualizacao = consulta && 'atualizacao' in consulta ? consulta.atualizacao : null;
  if (consulta?.situacao === 'foraDoAr' || atualizacao?.foraDesde || (falhou && !painel))
    return SEGUNDOS_ATE_TENTAR * 1000;
  return atualizacao?.emAndamento ? ESPERA_MINIMA : null;
}

const limpar = (ponto: Ponto): Ponto => (ponto.grafico?.barras.length === 0 ? { ...ponto, grafico: null } : ponto);

/** Gráfico sem barras vale o mesmo que gráfico nenhum: as telas só precisam conhecer o segundo caso. */
function semGraficoVazio(relatorio: Relatorio): Relatorio {
  return { ...relatorio, consertar: relatorio.consertar.map(limpar), manter: relatorio.manter.map(limpar) };
}
