// Faz o papel da API com os exemplos. A busca de mentira leva uns 9 segundos para dar tempo de ver a tela.
import type { Painel } from '..';
import type { Evolucao } from '../contrato';
import { evolucao, recemAssumida } from './evolucao';
import { completo, parcial } from './relatorio';

const LIMITE = 200;
const SEGUNDOS_POR_PARTIDA = 0.05;
const META = 'retake-exemplo-meta';

let inicio: number | null = null;

export async function analisar(conta: string): Promise<Painel> {
  if (conta.toLowerCase() === 'ninguem#0000') return { consulta: { situacao: 'naoEncontrado' }, meta: null };
  inicio = Date.now();
  return consultar();
}

export function consultar(): Painel {
  const total = completo.amostra.partidas;
  const baixadas = inicio === null ? total : Math.floor((Date.now() - inicio) / 1000 / SEGUNDOS_POR_PARTIDA);
  const meta = metaAssumida();
  if (baixadas >= total) return { consulta: { situacao: 'pronta', relatorio: completo }, meta };
  const progresso = {
    baixadas,
    limite: LIMITE,
    segundosPorPartida: SEGUNDOS_POR_PARTIDA,
    parcial: baixadas < 20 ? null : parcialCom(baixadas - (baixadas % 20)),
  };
  return { consulta: { situacao: 'buscando', progresso }, meta };
}

function parcialCom(partidas: number) {
  const relatorio = partidas < 100 ? parcial : completo;
  const { rounds, vitorias, partidas: base } = relatorio.amostra;
  const amostra = {
    ...relatorio.amostra,
    partidas,
    rounds: Math.round((rounds / base) * partidas),
    vitorias: Math.round((vitorias / base) * partidas),
  };
  return { ...relatorio, amostra, faltamParaConselhos: Math.max(0, 100 - partidas) };
}

export function assumirMeta(pontoId: string): Evolucao {
  localStorage.setItem(META, pontoId);
  const meta = metaAssumida();
  if (!meta) throw new Error(`Não há meta para ${pontoId}.`);
  return meta;
}

export function desfazerMeta() {
  localStorage.removeItem(META);
}

export function apagarTudo() {
  inicio = null;
  desfazerMeta();
}

/** O primeiro ponto já volta com 8 sessões, para a tela de evolução ter o que mostrar. */
function metaAssumida(): Evolucao | null {
  const id = localStorage.getItem(META);
  if (id === evolucao.pontoId) return evolucao;
  const ponto = completo.consertar.find(p => p.id === id && p.meta);
  return ponto ? recemAssumida(ponto) : null;
}
