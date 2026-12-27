import { expect, it } from 'vitest';
import { alongar, comTextoLongo, oitoPartidas } from './estados';
import { completo, parcial, poucas } from './relatorio';

it('os mapas somam as partidas e as vitórias da amostra', () => {
  const { lista } = completo.mapas;
  expect(lista.reduce((s, m) => s + m.vitorias + m.derrotas + m.empates, 0)).toBe(completo.amostra.partidas);
  expect(lista.reduce((s, m) => s + m.vitorias, 0)).toBe(completo.amostra.vitorias);
  expect(poucas.mapas.lista.reduce((s, m) => s + m.vitorias + m.derrotas, 0)).toBe(poucas.amostra.partidas);
});

it('o sinal e o veredito de cada número combinam com a margem dele', () => {
  const relatorios = [completo, parcial, poucas];
  for (const { numeros, mira } of [...relatorios, ...relatorios.flatMap(r => r.filtro.cortes)]) {
    const medidas = [...numeros, ...mira.armas.map(a => ({ ...a, outros: a.media }))];
    for (const medida of medidas) {
      const { sinal, veredito, outros, margemDaDiferenca } = medida;
      const [menor, maior] = margemDaDiferenca;
      const passaPeloZero = menor <= 0 && maior >= 0;
      if (sinal === 'forte' || sinal === 'fraco') expect(passaPeloZero).toBe(false);
      if (sinal === 'igual') {
        const id = 'id' in medida ? medida.id : medida.arma;
        const pontaMaisLonge = Math.max(-menor, maior);
        if (id === 'kast') expect(pontaMaisLonge).toBeLessThanOrEqual(4);
        else if (id === 'adr' || id === 'acs') expect(pontaMaisLonge).toBeLessThanOrEqual(0.1 * outros);
        else expect((maior - menor) / 2).toBeLessThanOrEqual(0.15 * outros);
      }
      expect(['Na média', 'Ainda não dá para dizer'].includes(veredito)).toBe(passaPeloZero);
    }
  }
});

it('toda arma com HS% está na lista das armas, uma vez', () => {
  for (const { melhorArma, mira } of [completo, parcial, poucas, ...completo.filtro.cortes]) {
    const nomes = melhorArma.armas.map(a => a.arma);
    expect(new Set(nomes).size).toBe(nomes.length);
    expect(nomes).toEqual(expect.arrayContaining(mira.armas.map(a => a.arma)));
  }
});

it('o texto longo tem pelo menos 50% a mais e não mexe em id nem número', () => {
  expect(alongar('Aqueça antes da primeira').length).toBeGreaterThanOrEqual(36);
  const longo = comTextoLongo(completo);
  expect(longo.consertar[0]?.id).toBe('primeira-da-sessao');
  expect(longo.amostra).toEqual(completo.amostra);
  expect(longo.consertar[0]?.titulo).not.toBe(completo.consertar[0]?.titulo);
  expect(longo.ultimaSessao).toEqual(completo.ultimaSessao);
});

it('cada partida da sessão tem um round para cada ponto do placar', () => {
  for (const { ganhos, perdidos, rounds } of [...completo.ultimaSessao.partidas, ...oitoPartidas]) {
    expect(rounds.filter(r => r.ganhou)).toHaveLength(ganhos);
    expect(rounds).toHaveLength(ganhos + perdidos);
  }
});
