import { expect, it } from 'vitest';
import { alongar, comTextoLongo } from './estados';
import { bateu, evolucao, naoBateu } from './evolucao';
import { completo, parcial, poucas } from './relatorio';

const media = (medidas: { valor: number }[]) => medidas.reduce((s, m) => s + m.valor, 0) / medidas.length;

it('as médias dos exemplos batem com as medidas', () => {
  for (const exemplo of [evolucao, bateu, naoBateu]) {
    expect(media(exemplo.antes)).toBeCloseTo(exemplo.mediaAntes, 1);
    expect(media(exemplo.depois)).toBeCloseTo(exemplo.media ?? NaN, 1);
  }
});

it('os mapas somam as partidas e as vitórias da amostra', () => {
  const { lista } = completo.mapas;
  expect(lista.reduce((s, m) => s + m.vitorias + m.derrotas + m.empates, 0)).toBe(completo.amostra.partidas);
  expect(lista.reduce((s, m) => s + m.vitorias, 0)).toBe(completo.amostra.vitorias);
  expect(poucas.mapas.lista.reduce((s, m) => s + m.vitorias + m.derrotas, 0)).toBe(poucas.amostra.partidas);
});

it('o sinal de cada número combina com a margem dele', () => {
  for (const { numeros, mira } of [completo, parcial, poucas]) {
    for (const {
      sinal,
      margemDaDiferenca: [menor, maior],
    } of [...numeros, ...mira.armas]) {
      expect(sinal === 'incerto').toBe(menor <= 0 && maior >= 0);
    }
  }
});

it('o texto longo tem pelo menos 50% a mais e não mexe em id nem número', () => {
  expect(alongar('Aqueça antes da primeira').length).toBeGreaterThanOrEqual(36);
  const longo = comTextoLongo(completo);
  expect(longo.consertar[0]?.id).toBe('primeira-da-sessao');
  expect(longo.amostra).toEqual(completo.amostra);
  expect(longo.consertar[0]?.titulo).not.toBe(completo.consertar[0]?.titulo);
});
