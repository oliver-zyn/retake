// Faz o papel da API com os exemplos. A busca de mentira leva uns 9 segundos para dar tempo de ver a tela.
import type { Evolucao, Fonte, Painel } from '..';
import { lerContaSalva, salvarConta } from '../contaSalva';
import { abrir } from './estados';
import { evolucao, recemAssumida } from './evolucao';
import { completo, parcial } from './relatorio';

const LIMITE = 200;
const SEGUNDOS_POR_PARTIDA = 0.05;
const META = 'retake-exemplo-meta';

/** "?estado=nada" abre a tela já nesse estado. */
const estado = new URLSearchParams(location.search).get('estado');

let inicio: number | null = null;
let buscadas = new Date(Date.now() - 600_000);

export const exemplos: Fonte = {
  contaSalva: () => (estado ? 'Exemplo#0000' : lerContaSalva()),
  buscaLigada: async () => true,

  async analisar(conta) {
    if (conta.toLowerCase() === 'ninguem#0000') return { consulta: { situacao: 'naoEncontrado' }, meta: null };
    inicio = Date.now();
    salvarConta(conta);
    return consultar();
  },

  consultar: async () => (estado ? abrir(estado) : consultar()),

  async atualizar() {
    buscadas = new Date();
    return estado ? abrir(estado) : consultar();
  },

  async assumirMeta(pontoId) {
    const ponto = completo.consertar.find(p => p.id === pontoId);
    if (estado && ponto) return recemAssumida(ponto);
    localStorage.setItem(META, pontoId);
    const meta = metaAssumida();
    if (!meta) throw new Error(`Não há meta para ${pontoId}.`);
    return meta;
  },

  async desfazerMeta() {
    localStorage.removeItem(META);
  },

  async apagarTudo() {
    inicio = null;
    localStorage.removeItem(META);
    salvarConta(null);
  },
};

function consultar(): Painel {
  const total = completo.amostra.partidas;
  const baixadas = inicio === null ? total : Math.floor((Date.now() - inicio) / 1000 / SEGUNDOS_POR_PARTIDA);
  const meta = metaAssumida();
  if (baixadas >= total) {
    const atualizacao = { em: buscadas.toISOString(), emAndamento: false, foraDesde: null };
    return { consulta: { situacao: 'pronta', relatorio: completo, atualizacao }, meta };
  }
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

/** O primeiro ponto já volta com 8 sessões, para a tela de evolução ter o que mostrar. */
function metaAssumida(): Evolucao | null {
  const id = localStorage.getItem(META);
  if (id === evolucao.pontoId) return evolucao;
  const ponto = completo.consertar.find(p => p.id === id && p.meta);
  return ponto ? recemAssumida(ponto) : null;
}
