// O que o desenho diz sem palavras: lado, forma e posição.
import { act, render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { describe, expect, it } from 'vitest';
import type { Numero, Ponto, Sinal } from '../dados';
import { completo, dueloDePerto } from '../dados/exemplos/relatorio';
import { Armas } from './Armas';
import { Deitadas } from './Deitadas';
import { escala } from './escala';
import { Grafico } from './Grafico';
import { Marca } from './Icones';
import { Numeros } from './Numeros';
import { Regua } from './Regua';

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

it('na FD, morrer menos fica do lado direito da régua', () => {
  const fd = completo.numeros.find(n => n.id === 'fd') as Numero;
  const { container } = render(
    <Numeros titulo="" numeros={[{ ...fd, valor: 1.5, outros: 2, margemDaDiferenca: [-0.8, -0.2] }]} />,
  );
  expect(lugar(container.querySelector('.voce'), 'left')).toBeGreaterThan(50);
});

it('as réguas das armas usam a mesma escala: faixa duas vezes maior é margem duas vezes maior', () => {
  const [arma] = completo.mira.armas as [(typeof completo.mira.armas)[number]];
  const mira = {
    ...completo.mira,
    armas: [
      { ...arma, arma: 'Vandal', margemDaDiferenca: [-2, 2] as [number, number] },
      { ...arma, arma: 'Phantom', margemDaDiferenca: [-4, 4] as [number, number] },
    ],
  };
  const { container } = render(<Armas escolha={completo.melhorArma} mira={mira} />);
  const [vandal, phantom] = [...container.querySelectorAll<HTMLElement>('.faixa')].map(f => parseFloat(f.style.width));
  expect(phantom).toBeCloseTo(2 * (vandal ?? 0));
});

it('nas barras deitadas, diferença de taxa leva sinal e nunca "%"', () => {
  const barras = [4.4, -2].map(v => ({
    rotulo: `Arma ${v}`,
    valor: v,
    margem: [v - 1, v + 1] as [number, number],
    partidas: 40,
    destaque: v > 0,
    taxas: null,
  }));
  const { container } = render(
    <Deitadas
      rotulo=""
      barras={barras}
      textos={barras.map(b => ({ titulo: b.rotulo, linhas: [] }))}
      unidade="porcento"
      prova
    />,
  );
  expect([...container.querySelectorAll('.valor')].map(v => v.textContent)).toEqual(['+4,4', '−2,0']);
});

describe('duas taxas lado a lado', () => {
  const grafico = dueloDePerto.grafico as NonNullable<Ponto['grafico']>;

  it('cada barra tem o seu nome e a sua taxa em texto, e o tamanho segue a taxa a partir do zero', () => {
    const { container } = render(<Grafico grafico={grafico} modo="resumo" sinal="fraco" />);
    const [perto] = [...container.querySelectorAll('[data-marca]')];
    expect([...(perto?.querySelectorAll('.linha') ?? [])].map(l => l.textContent)).toEqual([
      'você  44,6%',
      'outros  50,2%',
    ]);
    const [voce, outros] = [...(perto?.querySelectorAll<HTMLElement>('.trilho i') ?? [])].map(b =>
      parseFloat(b.style.width),
    );
    expect((voce ?? 0) / (outros ?? 1)).toBeCloseTo(44.6 / 50.2);
  });

  it('só a barra dele, no par do ponto, leva a cor do sinal, e quem ouve também sabe qual é', () => {
    const { container } = render(<Grafico grafico={grafico} modo="resumo" sinal="fraco" />);
    const destaques = [...container.querySelectorAll('.destaque')];
    expect(destaques).toHaveLength(1);
    expect(destaques[0]).toHaveClass('voce');
    expect(destaques[0]?.closest('[data-marca]')).toHaveTextContent('Perto É o deste ponto.');
  });

  it('a dica, que é o que se ouve ao andar com as setas, diz a taxa dele primeiro', async () => {
    render(<Grafico grafico={grafico} modo="resumo" sinal="fraco" />);
    act(() => screen.getByRole('group', { name: /Use as setas/ }).focus());
    await userEvent.keyboard('{Home}');
    const dica = screen.getByRole('status');
    expect(dica).toHaveTextContent('44,6% contra 50,2%');
    expect(dica).toHaveTextContent('diferença de −5,6');
  });

  it('na prova, a diferença e a margem ficam escritas, e a tabela traz tudo', () => {
    const { container } = render(<Grafico grafico={grafico} modo="prova" sinal="fraco" />);
    expect(container).toHaveTextContent('Diferença de −5,6, com margem de −9,1 a −2,3.');
    expect(container).not.toHaveTextContent('traço fino');
    expect(
      screen.getByRole('row', { name: 'Perto 44,6% 50,2% −5,6 de −9,1 a −2,3 180', hidden: true }),
    ).toBeInTheDocument();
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

it('nas barras, valor maior fica mais longe, e negativo fica do outro lado do zero', () => {
  const barra = (valor: number) => ({
    rotulo: '',
    valor,
    margem: [valor, valor] as [number, number],
    partidas: 1,
    destaque: false,
    taxas: null,
  });
  const { posicao, zero, trecho } = escala({ barras: [barra(4), barra(-2)], prova: false }, 0);
  expect(posicao(4)).toBeGreaterThan(zero);
  expect(posicao(-2)).toBeLessThan(zero);
  expect(trecho(0, 4).inicio).toBeCloseTo(zero);
  expect(trecho(0, -2).inicio + trecho(0, -2).tamanho).toBeCloseTo(zero);
  expect(trecho(0, 4).tamanho).toBeCloseTo(2 * trecho(0, -2).tamanho);
});
