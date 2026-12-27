import { existsSync } from 'node:fs';
import type { Locator, Page } from '@playwright/test';
import type { Ponto } from '../src/dados';
import { duelosNaDefesa } from '../src/dados/exemplos/estados';
import { completo, dueloDePerto } from '../src/dados/exemplos/relatorio';
import { TELAS } from './telas';
import { expect, test } from './teste';

const LARGURAS = [360, 390, 620, 768, 1000, 1001, 1280, 1920];

async function abrir(page: Page, endereco: string) {
  await page.emulateMedia({ reducedMotion: 'reduce' });
  await page.goto(endereco);
  await expect(page.getByRole('heading', { level: 1 })).toBeVisible();
  await page.evaluate(() => document.fonts.ready);
}

const painel = (page: Page) => page.getByRole('dialog');

/** Texto cortado, elemento para fora da tela ou por cima de outro. Com um painel aberto, olha só para ele. */
function problemasDeLayout(): string[] {
  const raiz = document.querySelector('dialog[open]') ?? document.body;
  const largura = document.documentElement.clientWidth;
  const problemas: string[] = [];
  const nome = (e: Element) =>
    `${e.tagName}.${e.getAttribute('class') ?? ''} "${(e.textContent ?? '').trim().slice(0, 40)}"`;
  if (document.documentElement.scrollWidth > largura)
    problemas.push(`rola de lado: ${document.documentElement.scrollWidth}`);

  const visivel = (e: Element) =>
    e.checkVisibility() &&
    getComputedStyle(e).clipPath !== 'inset(50%)' &&
    !e.closest('.so-leitor, .pular, [role="region"][tabindex], svg');
  for (const e of raiz.querySelectorAll('*')) {
    if (!visivel(e)) continue;
    const caixa = e.getBoundingClientRect();
    if (caixa.width > 0 && (caixa.right > largura + 1 || caixa.left < -1)) problemas.push(`fora da tela: ${nome(e)}`);
    const estilo = getComputedStyle(e);
    const rola = /auto|scroll/.test(estilo.overflowY);
    const corta =
      !rola && (estilo.overflowX !== 'visible' || estilo.overflowY !== 'visible' || estilo.textOverflow === 'ellipsis');
    if (corta && (e.scrollWidth > e.clientWidth + 1 || e.scrollHeight > e.clientHeight + 1)) {
      problemas.push(`cortado: ${nome(e)}`);
    }
  }

  // Cada trecho de texto ocupa o seu lugar: dois que se cruzam estão um por cima do outro.
  const textos: { texto: string; caixa: DOMRect }[] = [];
  const andar = document.createTreeWalker(raiz, NodeFilter.SHOW_TEXT);
  while (andar.nextNode()) {
    const pai = andar.currentNode.parentElement;
    const texto = andar.currentNode.textContent?.trim();
    if (!pai || !texto || !visivel(pai)) continue;
    const trecho = document.createRange();
    trecho.selectNodeContents(andar.currentNode);
    for (const caixa of trecho.getClientRects()) textos.push({ texto, caixa });
  }
  // A caixa do texto é mais alta que a letra: tira a sobra de cima e de baixo antes de comparar.
  const letra = ({ top, height }: DOMRect) => ({ topo: top + height * 0.15, base: top + height * 0.85 });
  for (const [i, a] of textos.entries()) {
    for (const b of textos.slice(i + 1)) {
      if (a.texto === b.texto) continue;
      const x = Math.min(a.caixa.right, b.caixa.right) - Math.max(a.caixa.left, b.caixa.left);
      const y = Math.min(letra(a.caixa).base, letra(b.caixa).base) - Math.max(letra(a.caixa).topo, letra(b.caixa).topo);
      if (x > 2 && y > 2) {
        problemas.push(`um sobre o outro: "${a.texto.slice(0, 30)}" e "${b.texto.slice(0, 30)}"`);
      }
    }
  }
  return [...new Set(problemas)];
}

/** Textos com contraste abaixo de 4,5:1 contra o fundo mais próximo. */
function contrasteBaixo(): string[] {
  const numeros = (cor: string) => (cor.match(/[\d.]+/g) ?? []).map(Number);
  const luz = (cor: number[]) => {
    const [r = 0, g = 0, b = 0] = cor.slice(0, 3).map(c => {
      const v = c / 255;
      return v <= 0.04045 ? v / 12.92 : ((v + 0.055) / 1.055) ** 2.4;
    });
    return 0.2126 * r + 0.7152 * g + 0.0722 * b;
  };
  const fundoDe = (e: Element | null): number[] => {
    for (let atual = e; atual; atual = atual.parentElement) {
      // Linha de grade, com o rótulo ao lado: não é o fundo do texto.
      if (atual.clientHeight <= 2 && getComputedStyle(atual).position === 'absolute') continue;
      const estilo = getComputedStyle(atual);
      // Botão pinta o fundo com degradê por causa do corte: a cor cheia é a última.
      const degrade = estilo.backgroundImage.match(/rgb\([^)]*\)/g)?.at(-1);
      if (degrade) return numeros(degrade);
      const cor = numeros(estilo.backgroundColor);
      if (cor.length === 3 || cor[3] === 1) return cor;
    }
    return numeros(getComputedStyle(document.documentElement).backgroundColor);
  };
  const baixos: string[] = [];
  const andar = document.createTreeWalker(
    document.querySelector('dialog[open]') ?? document.body,
    NodeFilter.SHOW_TEXT,
  );
  while (andar.nextNode()) {
    const pai = andar.currentNode.parentElement;
    const texto = andar.currentNode.textContent?.trim();
    if (!pai || !texto || !pai.checkVisibility() || pai.closest('.so-leitor, .pular, script')) continue;
    const [a, b] = [luz(numeros(getComputedStyle(pai).color)), luz(fundoDe(pai))];
    const razao = (Math.max(a, b) + 0.05) / (Math.min(a, b) + 0.05);
    if (razao < 4.5) baixos.push(`${razao.toFixed(2)} "${texto.slice(0, 40)}"`);
  }
  return baixos;
}

for (const [tela, endereco] of Object.entries(TELAS)) {
  test(`${tela}: cabe de 360 a 1920 px, tudo legível`, async ({ page }) => {
    await abrir(page, endereco);
    for (const width of LARGURAS) {
      await page.setViewportSize({ width, height: 900 });
      expect.soft(await page.evaluate(problemasDeLayout), `${width} px`).toEqual([]);
    }
    expect(await page.evaluate(contrasteBaixo)).toEqual([]);
    // De novo, com tudo o que abre aberto.
    await page.evaluate(() => document.querySelectorAll('details').forEach(d => (d.open = true)));
    for (const width of LARGURAS) {
      await page.setViewportSize({ width, height: 900 });
      expect.soft(await page.evaluate(problemasDeLayout), `${width} px, aberto`).toEqual([]);
    }
    expect(await page.evaluate(contrasteBaixo)).toEqual([]);
  });

  test(`${tela}: teclado passa por todos os controles, com foco visível e alvo de 44 px`, async ({ page }) => {
    await page.setViewportSize({ width: 390, height: 844 });
    await abrir(page, endereco);
    // De um grupo de opções o Tab para só na marcada: entre elas quem anda são as setas.
    const total = await page.evaluate(
      () =>
        [
          ...document.querySelectorAll(
            'a, button:enabled, input:not([type="radio"]), input:checked[type="radio"], summary, [tabindex="0"]',
          ),
        ].filter(e => e.checkVisibility()).length,
    );
    let vistos = 0;
    for (let i = 0; i < total; i++) {
      await page.keyboard.press('Tab');
      const foco = await page.evaluate(() => {
        const e = document.activeElement;
        if (!e || e === document.body) return null;
        // O título de um ponto se toca na linha inteira
        const alvo = e.matches('.esticado')
          ? ((e as HTMLElement).offsetParent ?? e)
          : e.matches('input[type="checkbox"], input[type="radio"]')
            ? (e.closest('label') ?? e)
            : e;
        const novo = !e.hasAttribute('data-visto');
        e.setAttribute('data-visto', '');
        return {
          novo,
          quem: `${e.tagName} ${(e.getAttribute('aria-label') ?? e.textContent ?? '').trim().slice(0, 50)} ${e.getAttribute('href') ?? e.id}`,
          contorno: getComputedStyle(e).outlineStyle,
          altura: Math.round(alvo.getBoundingClientRect().height),
        };
      });
      if (!foco) break;
      if (foco.novo) vistos++;
      expect.soft(foco.contorno, foco.quem).toBe('solid');
      expect.soft(foco.altura, foco.quem).toBeGreaterThanOrEqual(44);
    }
    expect(vistos).toBe(total);
  });
}

for (const tela of ['relatorio', 'relatorio-longo', 'relatorio-api-fora', 'poucas'] as const) {
  test(`${tela}: tudo o que abre cabe, se lê e devolve o foco`, async ({ page }) => {
    await abrir(page, TELAS[tela]);
    const botoes = page.locator('button[aria-haspopup="dialog"]');
    const total = await botoes.count();
    expect(total).toBeGreaterThan(10);
    for (let i = 0; i < total; i++) {
      const botao = botoes.nth(i);
      const nome = await botao.innerText();
      await botao.focus();
      await page.keyboard.press('Enter');
      await expect(painel(page), nome).toBeVisible();
      for (const width of [360, 1280]) {
        await page.setViewportSize({ width, height: 800 });
        expect.soft(await page.evaluate(problemasDeLayout), `${nome}, ${width} px`).toEqual([]);
      }
      expect.soft(await page.evaluate(contrasteBaixo), nome).toEqual([]);
      await page.keyboard.press('Escape');
      await expect(painel(page), nome).toBeHidden();
      await expect(botao, nome).toBeFocused();
    }
  });
}

const MODOS: Record<string, { acionar: (alvo: Locator) => Promise<void> }> = {
  mouse: { acionar: alvo => alvo.click() },
  toque: { acionar: alvo => alvo.tap() },
  teclado: { acionar: alvo => alvo.press('Enter') },
};

for (const width of [360, 1280]) {
  for (const [modo, { acionar }] of Object.entries(MODOS)) {
    test.describe(`${width} px, ${modo}`, () => {
      test.use({ viewport: { width, height: 800 }, hasTouch: modo === 'toque' });

      test('o que saiu da primeira vista está a um toque', async ({ page }) => {
        await abrir(page, TELAS.relatorio);
        const explicacao = (id: string) => completo.explicacoes.find(e => e.id === id)?.exemplo ?? id;
        const [primeiro, segundo] = completo.consertar as [Ponto, Ponto];
        const abre: [string | RegExp, (string | undefined)[]][] = [
          [primeiro.titulo, [primeiro.frase, primeiro.efeito, ...['saldo', 'sessao', 'certeza'].map(explicacao)]],
          [segundo.titulo, [segundo.frase, segundo.porQueNaoMais ?? undefined, segundo.treino?.frase]],
          [completo.lugares[0]?.chamada ?? '?', [completo.lugares[0]?.frase, completo.lugares[0]?.rever]],
          ...completo.numeros.map(({ id, nome }): [RegExp, string[]] => [
            new RegExp(` ${id === 'trades' ? 'Trades' : nome} outros`),
            [explicacao(id)],
          ]),
        ];
        for (const [nome, textos] of abre) {
          await acionar(page.getByRole('button', { name: nome }));
          for (const texto of textos) await expect(painel(page).getByText(texto ?? '?')).toBeAttached();
          await acionar(painel(page).getByRole('button', { name: 'Fechar' }));
          await expect(painel(page)).toBeHidden();
        }
      });
    });
  }
}

for (const tela of ['relatorio', 'relatorio-longo', 'poucas'] as const) {
  test(`${tela}: só com as últimas 20, também cabe e se lê`, async ({ page }) => {
    await abrir(page, TELAS[tela]);
    await page.getByRole('radio', { name: 'Últimas 20' }).check();
    await expect(page.getByRole('region', { name: 'Seus números' }).getByRole('status')).toContainText('20 partidas');
    await page.evaluate(() => document.querySelectorAll('details').forEach(d => (d.open = true)));
    for (const width of LARGURAS) {
      await page.setViewportSize({ width, height: 900 });
      expect.soft(await page.evaluate(problemasDeLayout), `${width} px`).toEqual([]);
    }
    expect(await page.evaluate(contrasteBaixo)).toEqual([]);
  });
}

test('o filtro troca pelas setas em 360 px, e recarregar não perde a escolha', async ({ page }) => {
  await page.setViewportSize({ width: 360, height: 800 });
  await abrir(page, TELAS.relatorio);
  await page.getByRole('radio', { name: 'Todas' }).focus();
  for (const quantas of [100, 50, 20]) {
    await page.keyboard.press('ArrowDown');
    await expect(page.getByRole('radio', { name: `Últimas ${quantas}` })).toBeFocused();
    await expect(page.getByRole('region', { name: 'Seus números' }).getByRole('status')).toContainText(
      `${quantas} partidas`,
    );
  }
  const alturas = await page
    .getByRole('group', { name: 'Partidas' })
    .locator('label')
    .evaluateAll(rotulos => rotulos.map(r => r.getBoundingClientRect().height));
  expect(Math.min(...alturas)).toBeGreaterThanOrEqual(44);
  await page.reload();
  await expect(page.getByRole('radio', { name: 'Últimas 20' })).toBeChecked();
  await expect(page.getByRole('region', { name: 'Seus números' }).getByRole('status')).toContainText('20 partidas');
});

test('os pontos dos mapas começam todos no mesmo lugar e têm o mesmo tamanho', async ({ page }) => {
  await abrir(page, TELAS.relatorio);
  for (const width of [360, 1280]) {
    await page.setViewportSize({ width, height: 900 });
    const pontos = await page
      .getByRole('region', { name: 'Mapas' })
      .locator('li svg')
      .evaluateAll(svgs =>
        svgs.map(svg => {
          const { left, width: largura } = (svg.querySelector('circle') as Element).getBoundingClientRect();
          return `${left.toFixed(1)} ${largura.toFixed(1)}`;
        }),
      );
    expect(pontos).toHaveLength(completo.mapas.lista.length);
    expect(new Set(pontos).size, `${width} px`).toBe(1);
  }
});

for (const [tela, ponto] of [
  ['relatorio', completo.consertar[0] as Ponto],
  ['relatorio-maior-conselho', duelosNaDefesa],
  ['sessao-8-maior-conselho', duelosNaDefesa],
] as const) {
  for (const [width, height] of [
    [360, 740],
    [390, 844],
    [1280, 800],
  ] as const) {
    test(`${tela}: em ${width} px, o conselho e o treino aparecem sem rolar`, async ({ page }) => {
      await page.setViewportSize({ width, height });
      await abrir(page, TELAS[tela]);
      for (const texto of [ponto.titulo, ponto.curta, ponto.treino?.curta ?? '?'])
        await expect(page.getByText(texto).first()).toBeInViewport({ ratio: 1 });
      // No computador, a sessão inteira também, por maior que seja
      if (width > 1000) await expect(page.getByRole('region', { name: 'Última sessão' })).toBeInViewport({ ratio: 1 });
    });
  }
}

test('no celular, o relatório cabe em 350 palavras e 4 telas', async ({ page }) => {
  await page.setViewportSize({ width: 390, height: 844 });
  await abrir(page, TELAS['relatorio-um-lugar']);
  const { palavras, altura } = await page.evaluate(() => {
    const alto = document.documentElement.scrollHeight;
    document.querySelectorAll('.so-leitor, .pular').forEach(e => e.remove());
    return { altura: alto, palavras: document.body.innerText.split(/\s+/).filter(p => /[\p{L}\d]/u.test(p)).length };
  });
  expect(palavras).toBeLessThanOrEqual(350);
  expect(altura).toBeLessThanOrEqual(4 * 844);
});

test('os traços de todas as partidas usam a mesma escala, e o placar fica fora deles', async ({ page }) => {
  await abrir(page, TELAS['sessao-8']);
  for (const width of [360, 1280]) {
    await page.setViewportSize({ width, height: 800 });
    const partidas = await page
      .getByRole('region', { name: 'Última sessão' })
      .getByRole('listitem')
      .evaluateAll(lista =>
        lista.map(li => {
          const svg = li.querySelector('svg[class*="tracos"]') as SVGSVGElement;
          const { left } = svg.getBoundingClientRect();
          return `${left.toFixed(1)} ${svg.getScreenCTM()?.a.toFixed(3)}`;
        }),
      );
    expect(partidas).toHaveLength(8);
    expect(new Set(partidas).size, `${width} px`).toBe(1);
  }
});

test.describe('arte da Riot', () => {
  const pedidas = (page: Page) => {
    const nomes = new Set<string>();
    page.on('request', pedido => {
      // No desenvolvimento, o endereço de cada imagem também chega por um módulo com o nome dela
      const nome = pedido.resourceType() === 'image' && pedido.url().match(/([^/]+)\.webp/)?.[1];
      if (nome) nomes.add(nome);
    });
    return nomes;
  };

  test('só baixa a imagem que a tela mostra', async ({ page }) => {
    test.skip(!existsSync('src/arte'), 'sem a pasta da arte não há o que baixar');
    const nomes = pedidas(page);
    await abrir(page, '/');
    await page.waitForLoadState('networkidle');
    expect([...nomes]).toEqual([]);
    await abrir(page, TELAS.relatorio);
    await page.getByRole('contentinfo').scrollIntoViewIfNeeded();
    await page.waitForLoadState('networkidle');
    expect([...nomes].toSorted()).toEqual(['guardian', 'killjoy', 'operator', 'phantom', 'sheriff', 'vandal', 'yoru']);
  });

  test.describe('sem ela', () => {
    test.use({ erroEsperado: /Failed to load resource/ });

    test('a página continua inteira', async ({ page }) => {
      await page.route('**/*.webp*', rota =>
        rota.request().resourceType() === 'image' ? rota.abort() : rota.continue(),
      );
      await abrir(page, TELAS.relatorio);
      await page.getByRole('contentinfo').scrollIntoViewIfNeeded();
      await expect(page.locator('img')).toHaveCount(0);
      const sessao = page.getByRole('region', { name: 'Última sessão' });
      await expect(sessao.locator('svg text')).toHaveText(['Yo', 'Ki', 'Ve']);
      for (const width of LARGURAS) {
        await page.setViewportSize({ width, height: 900 });
        expect.soft(await page.evaluate(problemasDeLayout), `${width} px`).toEqual([]);
      }
    });
  });
});

for (const tela of ['carregando-inicio', 'carregando', 'carregando-100'] as const) {
  test(`${tela}: em 360 px, diz que dá para fechar a página sem rolar`, async ({ page }) => {
    await page.setViewportSize({ width: 360, height: 740 });
    await abrir(page, TELAS[tela]);
    await expect(page.getByText(/Pode fechar a página/)).toBeInViewport({ ratio: 1 });
  });
}

for (const [endereco, sinal] of [
  [TELAS.ponto, 'fraco'],
  [TELAS['ponto-agente'], 'fraco'],
  [TELAS['ponto-duelos'], 'fraco'],
  ['/ponto/em-pe?estado=fortes-com-grafico', 'forte'],
  ['/ponto/deitado?estado=fortes-com-grafico', 'forte'],
] as const) {
  test(`${endereco}: a barra em destaque é ${sinal === 'fraco' ? 'vermelha' : 'clara'}`, async ({ page }) => {
    await abrir(page, endereco);
    const barra = page.locator('figure [class*="destaque"]');
    const cor = await barra.evaluate(
      (b, variavel) => {
        const amostra = document.createElement('i');
        amostra.style.color = `var(${variavel})`;
        b.append(amostra);
        return getComputedStyle(amostra).color;
      },
      sinal === 'fraco' ? '--cor-acao' : '--cor-texto',
    );
    await expect(barra).toHaveCSS('background-color', cor);
  });
}

for (const width of [360, 1280]) {
  test(`${width} px: no gráfico das duas taxas, as barras saem do mesmo ponto e a maior taxa é a mais comprida`, async ({
    page,
  }) => {
    await page.setViewportSize({ width, height: 800 });
    await abrir(page, TELAS['ponto-duelos']);
    const barras = await page
      .locator('figure [data-marca] [class*="trilho"] i')
      .evaluateAll(is => is.map(i => i.getBoundingClientRect()).map(({ left, width: largura }) => ({ left, largura })));
    const taxas = dueloDePerto.grafico?.barras.flatMap(b => [b.taxas?.voce ?? 0, b.taxas?.outros ?? 0]) ?? [];
    expect(barras).toHaveLength(taxas.length);
    expect(new Set(barras.map(b => Math.round(b.left))).size).toBe(1);
    const porTaxa = (barras[0]?.largura ?? 0) / (taxas[0] ?? 1);
    // Em 360 px, um ponto de diferença ainda tem de se ver
    expect(porTaxa).toBeGreaterThan(2);
    for (const [i, { largura }] of barras.entries()) expect(largura / (taxas[i] ?? 1)).toBeCloseTo(porTaxa, 1);
  });
}

for (const width of [360, 1280]) {
  test(`${width} px: no desenho do lugar, os pontos e as letras dos sites se enxergam`, async ({ page }) => {
    await page.setViewportSize({ width, height: 800 });
    await abrir(page, TELAS.relatorio);
    const desenhos = page.getByRole('img');
    await expect(desenhos).toHaveCount(completo.lugares.length);
    for (const medidas of await desenhos.evaluateAll(svgs =>
      svgs.map(svg => {
        const escala = (svg as SVGSVGElement).getScreenCTM()?.a ?? 0;
        const ponto = (qual: string) =>
          escala * parseFloat(getComputedStyle(svg.querySelector(`[class*="${qual}"]`) as Element).strokeWidth);
        const letras = [...svg.querySelectorAll('text')].map(t => escala * parseFloat(getComputedStyle(t).fontSize));
        return {
          mortes: ponto('mortes'),
          outras: ponto('outras'),
          letra: Math.min(...letras),
          altura: svg.getBoundingClientRect().height,
          fora: [...svg.querySelectorAll('text')].filter(t => {
            const [texto, mapa] = [t.getBoundingClientRect(), svg.getBoundingClientRect()];
            return (
              texto.top < mapa.top - 4 || texto.bottom > mapa.bottom + 4 || texto.left < 0 || texto.right > innerWidth
            );
          }).length,
        };
      }),
    )) {
      expect(medidas.mortes).toBeGreaterThanOrEqual(7);
      expect(medidas.outras).toBeGreaterThanOrEqual(3);
      expect(medidas.mortes).toBeGreaterThan(1.8 * medidas.outras);
      expect(medidas.letra).toBeGreaterThanOrEqual(16);
      expect(medidas.fora).toBe(0);
      // O mapa inteiro cabe na tela
      expect(medidas.altura).toBeLessThanOrEqual(600);
    }
  });
}

test('a frase da distância cabe em 360 px, em até três linhas', async ({ page }) => {
  await page.setViewportSize({ width: 360, height: 800 });
  await abrir(page, TELAS.relatorio);
  const frase = page.getByRole('region', { name: 'Armas' }).getByText(completo.melhorArma.distancia?.curta ?? '?');
  const medidas = await frase.evaluate(p => {
    const texto = document.createRange();
    texto.selectNodeContents(p);
    const { left, right } = texto.getBoundingClientRect();
    const linhas = new Set([...texto.getClientRects()].map(r => Math.round(r.top)));
    return { left, right, linhas: linhas.size };
  });
  expect(medidas.left).toBeGreaterThanOrEqual(0);
  expect(medidas.right).toBeLessThanOrEqual(360);
  expect(medidas.linhas).toBeLessThanOrEqual(3);
});

test('o nome do mapa não quebra no meio em 360 px, nem com empate no placar', async ({ page }) => {
  await page.setViewportSize({ width: 360, height: 800 });
  await abrir(page, TELAS.relatorio);
  const mapas = page.getByRole('region', { name: 'Mapas' });
  await expect(mapas.getByText('12 vitórias, 10 derrotas, 2 empates')).toBeAttached();
  const nomes = mapas.locator('li b');
  await expect(nomes).toHaveCount(completo.mapas.lista.length);
  const linhas = await nomes.evaluateAll(bs => bs.map(b => b.getClientRects().length));
  expect(new Set(linhas)).toEqual(new Set([1]));
});

test('com redução de movimento, o painel e a barra da busca aparecem na hora', async ({ page }) => {
  const duracao = (alvo: Locator) => alvo.evaluate(e => getComputedStyle(e).transitionDuration);
  const barra = page.getByRole('progressbar').locator('i');
  await page.goto(TELAS.carregando);
  expect(await duracao(barra)).not.toBe('0s');
  await page.emulateMedia({ reducedMotion: 'reduce' });
  expect(parseFloat(await duracao(barra))).toBeLessThan(0.01);
  await page.getByRole('button', { name: 'Créditos' }).click();
  expect(await page.evaluate(() => document.getAnimations().length)).toBe(0);
});

test('texto a 200% continua cabendo no celular e no computador', async ({ page }) => {
  await abrir(page, TELAS['relatorio-longo']);
  await page.addStyleTag({ content: 'html { font-size: 200% }' });
  await page.getByRole('radio', { name: 'Últimas 20' }).check();
  for (const width of [390, 1280]) {
    await page.setViewportSize({ width, height: 900 });
    expect.soft(await page.evaluate(problemasDeLayout), `${width} px`).toEqual([]);
  }
});
