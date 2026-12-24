import { useCallback, useEffect, useRef, useState } from 'react';
import type { Conta, Fonte, Painel, Relatorio } from './dados';

export interface Retake {
  conta: Conta | null;
  /** Nulo enquanto a primeira resposta não chega. */
  painel: Painel | null;
  /** O pedido não teve resposta. Diferente de foraDoAr, em que o Retake respondeu e a fonte das partidas não. */
  falhou: boolean;
  /** O relatório a mostrar: o pronto ou, a pedido, o parcial ou o salvo. */
  relatorio: Relatorio | null;
  analisar(conta: Conta): Promise<Painel>;
  /** Falso quando não houve resposta. */
  consultar(): Promise<boolean>;
  /** Nulo fecha o parcial ou o salvo e volta para a busca ou para o aviso de fora do ar. */
  abrirRelatorio(relatorio: Relatorio | null): void;
  assumirMeta(pontoId: string): Promise<void>;
  desfazerMeta(): Promise<void>;
  apagarTudo(): Promise<void>;
}

const ESPERA_MINIMA = 500;
const ESPERA_MAXIMA = 5000;

export function useRetake(fonte: Fonte): Retake {
  const [conta, setConta] = useState(() => fonte.contaSalva());
  const [painel, setPainel] = useState<Painel | null>(null);
  const [falhou, setFalhou] = useState(false);
  const [respostas, setRespostas] = useState(0);
  const [aberto, setAberto] = useState<Relatorio | null>(null);
  // Uma resposta pedida antes da última ação não vale mais: ela traria de volta a meta desfeita ou a conta apagada.
  const pedido = useRef(0);

  const consultar = useCallback(async () => {
    const este = ++pedido.current;
    try {
      const novo = await fonte.consultar();
      if (este !== pedido.current) return true;
      setPainel(novo);
      setFalhou(false);
      return true;
    } catch {
      if (este === pedido.current) setFalhou(true);
      return false;
    } finally {
      setRespostas(n => n + 1);
    }
  }, [fonte]);

  useEffect(() => {
    // oxlint-disable-next-line react/set-state-in-effect -- só muda o estado quando a resposta chega
    if (conta && !painel) void consultar();
  }, [conta, painel, consultar]);

  const buscando = painel?.consulta.situacao === 'buscando' ? painel.consulta.progresso : null;
  useEffect(() => {
    if (!buscando) return;
    const espera = Math.min(ESPERA_MAXIMA, Math.max(ESPERA_MINIMA, buscando.segundosPorPartida * 1000));
    const id = setTimeout(() => void consultar(), espera);
    return () => clearTimeout(id);
    // Conta as respostas para a busca seguir também depois de uma que falhou ou foi descartada.
  }, [buscando, respostas, consultar]);

  async function analisar(nova: Conta) {
    const este = ++pedido.current;
    const resposta = await fonte.analisar(nova);
    if (este !== pedido.current || resposta.consulta.situacao === 'naoEncontrado') return resposta;
    setPainel(resposta);
    setConta(nova);
    setAberto(null);
    setFalhou(false);
    return resposta;
  }

  async function assumirMeta(pontoId: string) {
    const meta = await fonte.assumirMeta(pontoId);
    pedido.current++;
    setPainel(atual => atual && { ...atual, meta });
  }

  async function desfazerMeta() {
    await fonte.desfazerMeta();
    pedido.current++;
    setPainel(atual => atual && { ...atual, meta: null });
  }

  async function apagarTudo() {
    await fonte.apagarTudo();
    pedido.current++;
    setConta(null);
    setPainel(null);
    setAberto(null);
    setFalhou(false);
  }

  const consulta = painel?.consulta;
  return {
    conta,
    painel,
    falhou,
    relatorio: consulta?.situacao === 'pronta' ? consulta.relatorio : aberto,
    analisar,
    consultar,
    abrirRelatorio: setAberto,
    assumirMeta,
    desfazerMeta,
    apagarTudo,
  };
}
