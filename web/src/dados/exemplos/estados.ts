// Só no desenvolvimento: cada estado que a tela pode ter, aberto por ?estado=nome.
import type { Atualizacao, Consulta, Painel, Ponto, Relatorio } from '../contrato';
import { agenteYoru, completo, dueloDePerto, manter, parcial, poucas, primeiraDaSessao, semDefeito } from './relatorio';

const haHoras = (horas: number) => new Date(Date.now() - horas * 3_600_000).toISOString();

export const emDia: Atualizacao = { em: haHoras(1), emAndamento: false, foraDesde: null };

const pronta = (relatorio: Relatorio, atualizacao = emDia): Painel => ({
  consulta: { situacao: 'pronta', relatorio, atualizacao },
});

const buscando = (baixadas: number, ate: Relatorio | null): Painel => ({
  consulta: { situacao: 'buscando', progresso: { baixadas, limite: 200, segundosPorPartida: 3, parcial: ate } },
});

const foraDoAr = (salvo: Extract<Consulta, { situacao: 'foraDoAr' }>['salvo']): Painel => ({
  consulta: { situacao: 'foraDoAr', desde: haHoras(2), salvo },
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
  'efeito',
  'resumo',
  'porQueNaoMais',
  'rotuloReferencia',
  'rotuloValor',
  'legenda',
  'rotulo',
  'teste',
  'resultado',
  'rever',
  'descricao',
  'palpite',
  'ressalva',
  'curta',
  'significado',
  'veredito',
  'detalhe',
  'conta',
  'comoContamos',
  'oQueE',
  'exemplo',
  'nota',
  'faltam',
  'numerosQueFaltam',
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
});

const vazio: Relatorio = {
  ...completo,
  consertar: [pelado(primeiraDaSessao)],
  manter: [],
  lugares: [],
  numeros: [],
  melhorArma: poucas.melhorArma,
  mira: { ...poucas.mira, armas: [] },
  mapas: { lista: [], melhor: null, pior: null, faltam: null },
  filtro: { ...completo.filtro, cortes: [] },
};

/** O conselho que mais ocupa a primeira tela, com os textos que a análise escreve. */
export const duelosNaDefesa: Ponto = {
  ...primeiraDaSessao,
  id: 'fb-defesa',
  titulo: 'Na defesa, pegue o primeiro duelo',
  frase: 'Você faz a FB em 43,2% dos rounds de defesa. Quem joga com os mesmos agentes, em 50,6%.',
  efeito: 'Custa cerca de 11 rounds a cada 10 partidas.',
  treino: {
    titulo: '15 minutos de DM procurando o duelo',
    frase:
      'Não segure ângulo: ande até o próximo inimigo, pare e atire primeiro. Conte só as kills em que você viu antes.',
    curta: 'Ande até o inimigo, pare e atire primeiro.',
  },
};

const ESTADOS: Record<string, () => Painel | Promise<never>> = {
  carregando: () => buscando(64, parcial),
  'carregando-inicio': () => buscando(3, null),
  'carregando-100': () =>
    buscando(120, { ...completo, amostra: { ...completo.amostra, partidas: 120, vitorias: 61, rounds: 2583 } }),
  relatorio: () => pronta(completo),
  'relatorio-longo': () => pronta(comTextoLongo(completo)),
  'relatorio-vazio': () => pronta(vazio),
  'relatorio-maior-conselho': () => pronta({ ...completo, consertar: [duelosNaDefesa] }),
  'relatorio-duelos': () => pronta({ ...completo, consertar: [dueloDePerto] }),
  'relatorio-duelos-longo': () => pronta(comTextoLongo({ ...completo, consertar: [dueloDePerto] })),
  'fortes-com-grafico': () =>
    pronta({
      ...completo,
      consertar: [],
      manter: [
        { ...primeiraDaSessao, id: 'em-pe', sinal: 'forte' },
        { ...agenteYoru, id: 'deitado', sinal: 'forte' },
      ],
    }),
  'relatorio-so-de-olho': () => pronta({ ...completo, consertar: completo.consertar.slice(2) }),
  poucas: () => pronta(poucas),
  'menos-de-20': () => ({ consulta: { situacao: 'semRelatorio', partidas: 11, atualizacao: emDia } }),
  atualizando: () => pronta(completo, { ...emDia, emAndamento: true }),
  'relatorio-api-fora': () => pronta(completo, { em: haHoras(24), emAndamento: true, foraDesde: haHoras(2) }),
  nada: () => pronta(semDefeito),
  'nada-com-lugar': () => pronta({ ...semDefeito, lugares: completo.lugares.slice(0, 1) }),
  'nada-vazio': () => pronta({ ...vazio, consertar: [], manter: manter.slice(0, 0) }),
  'nao-encontrado': () => ({ consulta: { situacao: 'naoEncontrado' } }),
  'api-fora': () => foraDoAr({ em: haHoras(24), relatorio: completo }),
  'api-fora-sem-salvo': () => foraDoAr(null),
  falha: () => Promise.reject(new Error('Falha de exemplo')),
};

export async function abrir(nome: string): Promise<Painel> {
  const estado = ESTADOS[nome];
  if (!estado) throw new Error(`Não existe o estado "${nome}". Use: ${Object.keys(ESTADOS).join(', ')}.`);
  return estado();
}
