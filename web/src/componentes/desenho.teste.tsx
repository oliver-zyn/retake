// O que o desenho diz sem palavras: lado, forma e posição.
import { render } from '@testing-library/react';
import { describe, expect, it } from 'vitest';
import type { Evolucao, Sinal } from '../dados';
import { evolucao } from '../dados/exemplos/evolucao';
import { escala } from './escala';
import { Marca } from './Icones';
import { Regua } from './Regua';
import { Sessoes } from './Sessoes';

const lugar = (elemento: Element | null | undefined, lado: 'left' | 'bottom') =>
  parseFloat((elemento as HTMLElement).style[lado]);

describe('régua', () => {
  const medir = (diferenca: number, maiorEMelhor: boolean) => {
    const { container } = render(
      <Regua diferenca={diferenca} margem={[diferenca - 1, diferenca + 1]} sinal="forte" maiorEMelhor={maiorEMelhor} />,
    );
    const faixa = container.querySelector('.faixa') as HTMLElement;
    const inicio = lugar(faixa, 'left');
    return { voce: lugar(container.querySelector('.voce'), 'left'), inicio, largura: parseFloat(faixa.style.width) };
  };

  it.each([
    ['maior é melhor e você tem mais', 2, true, 'direita'],
    ['maior é melhor e você tem menos', -2, true, 'esquerda'],
    ['menor é melhor e você tem menos', -2, false, 'direita'],
    ['menor é melhor e você tem mais', 2, false, 'esquerda'],
  ] as const)('%s', (_, diferenca, maiorEMelhor, lado) => {
    const { voce, inicio, largura } = medir(diferenca, maiorEMelhor);
    if (lado === 'direita') expect(voce).toBeGreaterThan(50);
    else expect(voce).toBeLessThan(50);
    expect(voce).toBeCloseTo(inicio + largura / 2);
  });
});

it('cada sinal tem a sua forma: a favor aponta para cima, contra para baixo', () => {
  const desenho = (sinal: Sinal) =>
    render(<Marca sinal={sinal} />)
      .container.querySelector('path')
      ?.getAttribute('d') ?? '';
  /** Altura da ponta, o primeiro vértice; no SVG, y cresce para baixo. */
  const ponta = (sinal: Sinal) => Number(desenho(sinal).match(/^M8 ([\d.]+)/)?.[1]);
  expect(ponta('forte')).toBeLessThan(8);
  expect(ponta('fraco')).toBeGreaterThan(8);
  expect(new Set((['forte', 'fraco', 'incerto', 'igual'] as const).map(desenho)).size).toBe(4);
});

describe('gráfico da evolução', () => {
  const medida = (data: string, valor: number) => ({ data, valor });
  const dados: Evolucao = {
    ...evolucao,
    alvo: 2,
    antes: [medida('2026-12-01T20:00:00-03:00', -4), medida('2026-12-02T20:00:00-03:00', 0)],
    mediaAntes: -2,
    depois: [medida('2026-12-03T20:00:00-03:00', 6), medida('2026-12-04T20:00:00-03:00', 8)],
    media: 7,
  };

  it('valor maior fica mais alto e cada média fica entre os pontos do seu trecho', () => {
    const { container } = render(<Sessoes evolucao={dados} unidadeDaJanela="sessões" />);
    const alturas = (seletor: string) => [...container.querySelectorAll(seletor)].map(e => lugar(e, 'bottom'));
    const [a = 0, b = 0, c = 0, d = 0] = alturas('[data-marca]');
    expect([a, b, c, d]).toEqual([a, b, c, d].toSorted((x, y) => x - y));
    const [antes, depois] = alturas('.media');
    expect(antes).toBeCloseTo((a + b) / 2);
    expect(depois).toBeCloseTo((c + d) / 2);
    const [meta = 0] = alturas('.meta');
    expect(meta).toBeGreaterThan(b);
    expect(meta).toBeLessThan(c);
  });
});

it('nas barras, valor maior fica mais longe, e negativo fica do outro lado do zero', () => {
  const barra = (valor: number) => ({
    rotulo: '',
    valor,
    margem: [valor, valor] as [number, number],
    partidas: 1,
    destaque: false,
  });
  const { posicao, zero, trecho } = escala({ barras: [barra(4), barra(-2)], prova: false, meta: null }, 0);
  expect(posicao(4)).toBeGreaterThan(zero);
  expect(posicao(-2)).toBeLessThan(zero);
  expect(trecho(0, 4).inicio).toBeCloseTo(zero);
  expect(trecho(0, -2).inicio + trecho(0, -2).tamanho).toBeCloseTo(zero);
  expect(trecho(0, 4).tamanho).toBeCloseTo(2 * trecho(0, -2).tamanho);
});
