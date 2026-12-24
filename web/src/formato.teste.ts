import { describe, expect, it } from 'vitest';
import {
  alvo,
  contagem,
  deQuando,
  desdeQuando,
  dia,
  diferenca,
  duracao,
  elos,
  hora,
  margemDaDiferenca,
  margemDoValor,
  periodo,
  valor,
  valorCurto,
} from './formato';

describe('valor', () => {
  it.each([
    [3.2, 'saldo', '+3,2'],
    [-1.25, 'saldo', '−1,3'],
    [0, 'saldo', '0,0'],
    [-0.04, 'saldo', '0,0'],
    [73, 'porcento', '73,0%'],
    [0.857, 'porRound', '0,86'],
    [148.6, 'inteiro', '149'],
    [1.0, 'razao', '1,00'],
    [12345, 'inteiro', '12.345'],
  ] as const)('%d em %s vira %s', (v, unidade, texto) => {
    expect(valor(v, unidade)).toBe(texto);
  });

  it('usa o sinal de menos, não o hífen', () => {
    expect(valor(-3.1, 'saldo')).not.toContain('-');
    expect(valor(-3.1, 'porcento')).toBe('−3,1%');
  });
});

it('número grande mostra porcentagem sem casas', () => {
  expect(valorCurto(19.6, 'porcento')).toBe('20%');
  expect(valorCurto(4.2, 'saldo')).toBe('+4,2');
});

it('diferença sempre leva sinal, menos no zero', () => {
  expect(diferenca(5, 'inteiro')).toBe('+5');
  expect(diferenca(-0.11, 'razao')).toBe('−0,11');
  expect(diferenca(0, 'porcento')).toBe('0,0');
  expect(margemDaDiferenca([-0.4, 2.3], 'porcento')).toBe('de −0,4 a +2,3');
  expect(margemDoValor([10, 20.5], 'porcento')).toBe('de 10,0% a 20,5%');
});

it('meta redonda fica sem casas', () => {
  expect(alvo(2, 'saldo')).toBe('+2');
  expect(alvo(2.5, 'saldo')).toBe('+2,5');
  expect(alvo(0, 'saldo')).toBe('0');
  expect(alvo(25, 'porcento')).toBe('25%');
});

it('concorda no singular e no plural', () => {
  expect(contagem(1, 'vitória', 'vitórias')).toBe('1 vitória');
  expect(contagem(0, 'vitória', 'vitórias')).toBe('0 vitórias');
  expect(contagem(3874, 'round', 'rounds')).toBe('3.874 rounds');
});

it('datas saem no fuso de quem lê', () => {
  expect(dia('2026-12-21T02:30:00Z')).toBe('20/12');
  expect(hora('2026-12-21T00:40:00Z')).toBe('21:40');
  expect(periodo('2026-10-05T20:00:00-03:00', '2026-12-20T20:00:00-03:00')).toBe('de 05/10 a 20/12/2026');
  expect(periodo('2026-12-05T20:00:00-03:00', '2027-01-02T20:00:00-03:00')).toBe('de 05/12/2026 a 02/01/2027');
});

it('conta os dias pelo calendário, não por 24 horas', () => {
  const agora = new Date('2026-12-21T00:30:00-03:00');
  expect(deQuando('2026-12-21T00:05:00-03:00', agora)).toBe('de hoje');
  expect(deQuando('2026-12-20T23:50:00-03:00', agora)).toBe('de ontem');
  expect(deQuando('2026-12-19T23:50:00-03:00', agora)).toBe('de 19/12');
});

it('a hora vem com o dia quando não é de hoje', () => {
  const agora = new Date('2026-12-21T00:30:00-03:00');
  expect(desdeQuando('2026-12-21T00:05:00-03:00', agora)).toBe('as 00:05');
  expect(desdeQuando('2026-12-20T21:40:00-03:00', agora)).toBe('ontem, às 21:40');
  expect(desdeQuando('2026-12-19T21:40:00-03:00', agora)).toBe('19/12, às 21:40');
});

it('resume a faixa de elo', () => {
  expect(elos({ eloMenor: 'Ascendant 1', eloMaior: 'Ascendant 3' })).toBe('Ascendant 1 a 3');
  expect(elos({ eloMenor: 'Platinum 2', eloMaior: 'Diamond 1' })).toBe('Platinum 2 a Diamond 1');
  expect(elos({ eloMenor: 'Gold 2', eloMaior: 'Gold 2' })).toBe('Gold 2');
  expect(elos({ eloMenor: 'Immortal 3', eloMaior: 'Radiant' })).toBe('Immortal 3 a Radiant');
});

it('tempo restante é aproximado', () => {
  expect(duracao(20)).toBe('menos de 1\u00a0min');
  expect(duracao(400)).toBe('uns 7\u00a0min');
});
