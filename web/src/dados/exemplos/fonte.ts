// Faz o papel da API com os exemplos. A busca de mentira leva uns 9 segundos para dar tempo de ver a tela.
import type { Fonte, Painel } from '..';
import { lerContaSalva, salvarConta } from '../contaSalva';
import { abrir } from './estados';
import { completo, parcial } from './relatorio';

const LIMITE = 200;
const SEGUNDOS_POR_PARTIDA = 0.05;

/** "?estado=nada" abre a tela já nesse estado. */
const estado = new URLSearchParams(location.search).get('estado');

let inicio: number | null = null;
let buscadas = new Date(Date.now() - 600_000);

export const exemplos: Fonte = {
  contaSalva: () => (estado ? 'Exemplo#0000' : lerContaSalva()),
  buscaLigada: async () => true,

  async analisar(conta) {
    if (conta.toLowerCase() === 'ninguem#0000') return { consulta: { situacao: 'naoEncontrado' } };
    inicio = Date.now();
    salvarConta(conta);
    return consultar();
  },

  consultar: async () => (estado ? abrir(estado) : consultar()),

  async atualizar() {
    buscadas = new Date();
    return estado ? abrir(estado) : consultar();
  },

  async apagarTudo() {
    inicio = null;
    salvarConta(null);
  },
};

function consultar(): Painel {
  const total = completo.amostra.partidas;
  const baixadas = inicio === null ? total : Math.floor((Date.now() - inicio) / 1000 / SEGUNDOS_POR_PARTIDA);
  if (baixadas >= total) {
    const atualizacao = { em: buscadas.toISOString(), emAndamento: false, foraDesde: null };
    return { consulta: { situacao: 'pronta', relatorio: completo, atualizacao } };
  }
  const progresso = {
    baixadas,
    limite: LIMITE,
    segundosPorPartida: SEGUNDOS_POR_PARTIDA,
    parcial: baixadas < 20 ? null : parcialCom(baixadas - (baixadas % 20)),
  };
  return { consulta: { situacao: 'buscando', progresso } };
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
  const cortes = relatorio.filtro.cortes.filter(c => c.partidas < partidas);
  return {
    ...relatorio,
    amostra,
    faltamParaConselhos: Math.max(0, 100 - partidas),
    filtro: { ...relatorio.filtro, cortes },
  };
}
