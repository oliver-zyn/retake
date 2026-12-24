// Tudo aqui é inventado: não vem de nenhum jogador nem de nenhuma partida.
import type { Evolucao, Ponto } from '../contrato';

const sessoes = (primeiroDia: string, valores: number[]) =>
  valores.map((valor, i) => {
    const data = new Date(primeiroDia);
    data.setDate(data.getDate() + Math.floor(i * 1.4));
    return { data: data.toISOString(), valor };
  });

const antes = sessoes(
  '2026-11-14T20:30:00-03:00',
  [4.7, -2.6, 1.8, 7.2, -5.9, 0.9, 3.3, -8.4, 2.2, -1.1, 6.4, -3.8, 5.1, -6.7, 1.2, 9.3, -4.9, -0.6, 2.9, -3.0],
);
const depois = sessoes('2026-12-13T20:15:00-03:00', [2.4, -3.5, 6.1, 1.3, 7.8, -1.9, 4.6, 3.2]);

export const evolucao: Evolucao = {
  pontoId: 'primeira-da-sessao',
  titulo: 'Aqueça antes da primeira',
  frase:
    'Em 8 sessões, a média da primeira partida foi a +2,5. Está acima da meta, mas 8 ainda é pouco: a média real pode estar entre −0,8 e +5,8.',
  tituloGrafico: 'Saldo da primeira da sessão',
  unidade: 'saldo',
  alvo: 2,
  janela: 20,
  rotuloJanela: 'primeiras partidas da sessão',
  media: 2.5,
  margem: [-0.8, 5.8],
  mediaAntes: 0.4,
  antes,
  depois,
  situacao: 'poucas',
};

const vinte = [
  ...depois,
  ...sessoes('2026-12-25T20:15:00-03:00', [5.2, 0.8, -2.2, 8.1, 3.9, 1.6, -4.0, 6.6, 2.7, 4.4, -0.7, 5.5]),
];

export const bateu: Evolucao = {
  ...evolucao,
  frase: 'Em 20 sessões, a média da primeira partida foi a +2,6. A meta era +2: o aquecimento está funcionando.',
  media: 2.6,
  margem: [0.8, 4.4],
  depois: vinte,
  situacao: 'bateu',
};

export const naoBateu: Evolucao = {
  ...evolucao,
  frase: 'Em 20 sessões, a média da primeira partida ficou em +0,6. Aquecer não bastou: a causa deve ser outra.',
  media: 0.6,
  margem: [-1.2, 2.4],
  depois: vinte.map(s => ({ ...s, valor: Math.round((s.valor - 2) * 10) / 10 })),
  situacao: 'naoBateu',
};

/** A meta no dia em que é assumida, sem nenhuma medida ainda. */
export function recemAssumida(ponto: Ponto): Evolucao {
  if (!ponto.meta) throw new Error(`O ponto ${ponto.id} não tem meta.`);
  return {
    pontoId: ponto.id,
    titulo: ponto.titulo,
    frase: 'Meta assumida. A primeira medida entra depois da sua próxima ranked.',
    tituloGrafico: ponto.titulo,
    unidade: ponto.meta.unidade,
    alvo: ponto.meta.alvo,
    janela: ponto.meta.janela,
    rotuloJanela: ponto.meta.rotuloJanela,
    media: null,
    margem: null,
    mediaAntes: ponto.meta.atual,
    antes: [],
    depois: [],
    situacao: 'poucas',
  };
}
