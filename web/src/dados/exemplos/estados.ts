// Só no desenvolvimento: cada estado que a tela pode ter, aberto por ?estado=nome.
import type { Atualizacao, Consulta, Evolucao, Painel, Ponto, Relatorio } from '../contrato';
import { bateu, evolucao, naoBateu, recemAssumida } from './evolucao';
import { completo, manter, parcial, poucas, primeiraDaSessao, semDefeito } from './relatorio';

const haHoras = (horas: number) => new Date(Date.now() - horas * 3_600_000).toISOString();

export const emDia: Atualizacao = { em: haHoras(1), emAndamento: false, foraDesde: null };

const pronta = (relatorio: Relatorio, meta: Evolucao | null = null, atualizacao = emDia): Painel => ({
  consulta: { situacao: 'pronta', relatorio, atualizacao },
  meta,
});

const buscando = (baixadas: number, ate: Relatorio | null): Painel => ({
  consulta: { situacao: 'buscando', progresso: { baixadas, limite: 200, segundosPorPartida: 3, parcial: ate } },
  meta: null,
});

const foraDoAr = (salvo: Extract<Consulta, { situacao: 'foraDoAr' }>['salvo']): Painel => ({
  consulta: { situacao: 'foraDoAr', desde: haHoras(2), salvo },
  meta: null,
});

/** Repete palavras do próprio texto até ele ficar 50% mais longo. */
export function alongar(texto: string): string {
  const palavras = texto.split(' ');
  let longo = texto;
  for (let i = 0; longo.length < texto.length * 1.5; i++) longo += ` ${palavras[i % palavras.length]}`;
  return longo;
}

const CHAVES_DE_TEXTO = new Set([
  'titulo',
  'frase',
  'resumo',
  'porQueNaoMais',
  'rotuloReferencia',
  'rotuloValor',
  'rotuloJanela',
  'tituloGrafico',
  'legenda',
  'rotulo',
  'teste',
  'resultado',
  'palpite',
  'ressalva',
  'elo',
]);

/** Alonga só o que a análise escreve; número, id e nome de mapa ou arma ficam como estão. */
export function comTextoLongo<T>(objeto: T): T {
  if (Array.isArray(objeto)) return objeto.map(comTextoLongo) as T;
  if (objeto === null || typeof objeto !== 'object') return objeto;
  return Object.fromEntries(
    Object.entries(objeto).map(([chave, v]) => [
      chave,
      typeof v === 'string' && CHAVES_DE_TEXTO.has(chave) ? alongar(v) : comTextoLongo(v),
    ]),
  ) as T;
}

const pelado = (ponto: Ponto): Ponto => ({
  ...ponto,
  porQueNaoMais: null,
  grafico: null,
  apoio: [],
  tentativas: [],
  causa: null,
  treino: null,
  meta: null,
});

const vazio: Relatorio = {
  ...completo,
  consertar: [pelado(primeiraDaSessao)],
  manter: [],
  numeros: [],
  mira: { elo: 'Platinum 3', armas: [] },
  mapas: { lista: [], melhor: null, pior: null },
};

const ESTADOS: Record<string, () => Painel | Promise<never>> = {
  carregando: () => buscando(64, parcial),
  'carregando-inicio': () => buscando(3, null),
  'carregando-100': () =>
    buscando(120, { ...completo, amostra: { ...completo.amostra, partidas: 120, vitorias: 61, rounds: 2583 } }),
  relatorio: () => pronta(completo),
  'relatorio-longo': () => pronta(comTextoLongo(completo), comTextoLongo(evolucao)),
  'relatorio-vazio': () => pronta(vazio),
  'relatorio-so-de-olho': () => pronta({ ...completo, consertar: completo.consertar.slice(2) }),
  poucas: () => pronta(poucas),
  'menos-de-20': () => ({ consulta: { situacao: 'semRelatorio', partidas: 11, atualizacao: emDia }, meta: null }),
  atualizando: () => pronta(completo, null, { ...emDia, emAndamento: true }),
  'relatorio-api-fora': () => pronta(completo, evolucao, { em: haHoras(24), emAndamento: true, foraDesde: haHoras(2) }),
  nada: () => pronta(semDefeito),
  'nada-vazio': () => pronta({ ...vazio, consertar: [], manter: manter.slice(0, 0) }),
  'nao-encontrado': () => ({ consulta: { situacao: 'naoEncontrado' }, meta: null }),
  'api-fora': () => foraDoAr({ em: haHoras(24), relatorio: completo }),
  'api-fora-sem-salvo': () => foraDoAr(null),
  falha: () => Promise.reject(new Error('Falha de exemplo')),
  'meta-nova': () => pronta(completo, recemAssumida(primeiraDaSessao)),
  meta: () => pronta(completo, evolucao),
  'meta-bateu': () => pronta(completo, bateu),
  'meta-nao-bateu': () => pronta(completo, naoBateu),
};

export async function abrir(nome: string): Promise<Painel> {
  const estado = ESTADOS[nome];
  if (!estado) throw new Error(`Não existe o estado "${nome}". Use: ${Object.keys(ESTADOS).join(', ')}.`);
  return estado();
}
