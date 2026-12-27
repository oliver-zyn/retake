// O que o desenho diz sem palavras: lado, forma e posição.
import { act, render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { describe, expect, it } from 'vitest';
import type { Lugar, Numero, PartidaDaSessao, Ponto, Sinal } from '../dados';
import { completo, dueloDePerto, partida } from '../dados/exemplos/relatorio';
import { Armas } from './Armas';
import { Deitadas } from './Deitadas';
import { escala } from './escala';
import { Grafico } from './Grafico';
import { Marca } from './Icones';
import { ondeVaiONome } from './Lugares';
import { Numeros } from './Numeros';
import { Regua } from './Regua';
import { larguraDe, Tracos } from './Tracos';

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

it('na FD, morrer menos fica do lado direito da régua', async () => {
  const fd = completo.numeros.find(n => n.id === 'fd') as Numero;
  render(<Numeros titulo="" numeros={[{ ...fd, valor: 1.5, outros: 2, margemDaDiferenca: [-0.8, -0.2] }]} />);
  await userEvent.click(screen.getByRole('button', { name: /^1,5/ }));
  expect(lugar(screen.getByRole('dialog').querySelector('.voce'), 'left')).toBeGreaterThan(50);
});

it('as réguas das armas usam a mesma escala: faixa duas vezes maior é margem duas vezes maior', async () => {
  const [arma] = completo.mira.armas as [(typeof completo.mira.armas)[number]];
  const mira = {
    ...completo.mira,
    armas: [
      { ...arma, arma: 'Vandal', margemDaDiferenca: [-2, 2] as [number, number] },
      { ...arma, arma: 'Phantom', margemDaDiferenca: [-4, 4] as [number, number] },
    ],
  };
  render(<Armas escolha={completo.melhorArma} mira={mira} />);
  const larguras: number[] = [];
  for (const nome of ['Vandal', 'Phantom']) {
    await userEvent.click(screen.getByRole('button', { name: nome }));
    const faixa = screen.getByRole('dialog').querySelector<HTMLElement>('.faixa');
    larguras.push(parseFloat(faixa?.style.width ?? ''));
    await userEvent.click(screen.getByRole('button', { name: 'Fechar' }));
  }
  expect(larguras[1]).toBeCloseTo(2 * (larguras[0] ?? 0));
});

describe('traços dos rounds', () => {
  const comecos = (rounds: PartidaDaSessao['rounds']) =>
    [
      ...(
        render(<Tracos rounds={rounds} largura={400} />)
          .container.querySelector('.ganhos')
          ?.getAttribute('d') ?? ''
      ).matchAll(/M(\d+)/g),
    ].map(m => Number(m[1]));
  const passos = (rounds: PartidaDaSessao['rounds']) =>
    comecos(rounds)
      .slice(1)
      .map((x, i) => x - (comecos(rounds)[i] ?? 0));
  const vaos = (rounds: PartidaDaSessao['rounds']) => passos(rounds).flatMap((passo, i) => (passo > 10 ? [i + 1] : []));
  const ganhos = (quantos: number) => partida('Split', 'Jett', 'ataque', 'G'.repeat(quantos)).rounds;

  it('há um vão na troca de lado e outro no começo da prorrogação, e nenhum dentro dela', () => {
    expect(vaos(ganhos(12))).toEqual([]);
    expect(vaos(ganhos(20))).toEqual([12]);
    expect(vaos(ganhos(34))).toEqual([12, 24]);
  });

  it('partida curta usa a escala das outras, e a que passa de 24 rounds abre espaço', () => {
    expect(larguraDe(ganhos(8))).toBe(larguraDe(ganhos(24)));
    expect(larguraDe(ganhos(38))).toBeGreaterThan(larguraDe(ganhos(24)));
  });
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
    />,
  );
  expect([...container.querySelectorAll('.valor')].map(v => v.textContent)).toEqual(['+4,4', '−2,0']);
});

describe('duas taxas lado a lado', () => {
  const grafico = dueloDePerto.grafico as NonNullable<Ponto['grafico']>;

  it('cada barra tem o seu nome e a sua taxa em texto, e o tamanho segue a taxa a partir do zero', () => {
    const { container } = render(<Grafico grafico={grafico} sinal="fraco" />);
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
    const { container } = render(<Grafico grafico={grafico} sinal="fraco" />);
    const destaques = [...container.querySelectorAll('.destaque')];
    expect(destaques).toHaveLength(1);
    expect(destaques[0]).toHaveClass('voce');
    expect(destaques[0]?.closest('[data-marca]')).toHaveTextContent('Perto 180 partidas É o deste ponto.');
  });

  it('a dica, que é o que se ouve ao andar com as setas, diz a taxa dele primeiro', async () => {
    render(<Grafico grafico={grafico} sinal="fraco" />);
    act(() => screen.getByRole('group', { name: /Use as setas/ }).focus());
    await userEvent.keyboard('{Home}');
    const dica = screen.getByRole('status');
    expect(dica).toHaveTextContent('44,6% contra 50,2%');
    expect(dica).toHaveTextContent('diferença de −5,6');
  });

  it('na prova, a diferença e a margem ficam escritas, e a tabela traz tudo', () => {
    const { container } = render(<Grafico grafico={grafico} sinal="fraco" />);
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
  const { posicao, zero, trecho } = escala([barra(4), barra(-2)], 0);
  expect(posicao(4)).toBeGreaterThan(zero);
  expect(posicao(-2)).toBeLessThan(zero);
  expect(trecho(0, 4).inicio).toBeCloseTo(zero);
  expect(trecho(0, -2).inicio + trecho(0, -2).tamanho).toBeCloseTo(zero);
  expect(trecho(0, 4).tamanho).toBeCloseTo(2 * trecho(0, -2).tamanho);
});

describe('nome do lugar no mapa', () => {
  const desenho = (x: number, y: number, sites: { nome: string; x: number; y: number }[] = []) => ({
    ...(completo.lugares[0]?.desenho as Lugar['desenho']),
    largura: 100,
    altura: 100,
    lugar: { nome: 'A Pocket', x, y },
    sites,
  });

  it.each([
    ['no meio, vai para cima', 40, 50, [], { lado: 1, vertical: -1 }],
    ['à direita, vai para o meio do mapa', 80, 50, [], { lado: -1, vertical: -1 }],
    ['encostado no alto, desce', 44.6, 5.3, [], { lado: 1, vertical: 1 }],
    [
      'com a letra de um site no caminho, muda de lado',
      40,
      50,
      [{ nome: 'A', x: 60, y: 37 }],
      { lado: -1, vertical: -1 },
    ],
  ])('%s', (_, x, y, sites, onde) => {
    expect(ondeVaiONome(desenho(x, y, sites))).toEqual(onde);
  });
});
