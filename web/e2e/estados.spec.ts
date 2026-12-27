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

/** Texto cortado, elemento para fora da tela ou por cima de outro. */
function problemasDeLayout(): string[] {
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
  for (const e of document.querySelectorAll('header *, main *, footer *')) {
    if (!visivel(e)) continue;
    const caixa = e.getBoundingClientRect();
    if (caixa.width > 0 && (caixa.right > largura + 1 || caixa.left < -1)) problemas.push(`fora da tela: ${nome(e)}`);
    const estilo = getComputedStyle(e);
    const corta =
      estilo.overflowX !== 'visible' || estilo.overflowY !== 'visible' || estilo.textOverflow === 'ellipsis';
    if (corta && (e.scrollWidth > e.clientWidth + 1 || e.scrollHeight > e.clientHeight + 1)) {
      problemas.push(`cortado: ${nome(e)}`);
    }
  }

  // Cada trecho de texto ocupa o seu lugar: dois que se cruzam estão um por cima do outro.
  const textos: { texto: string; caixa: DOMRect }[] = [];
  const andar = document.createTreeWalker(document.body, NodeFilter.SHOW_TEXT);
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
      // Botão e plano pintam o fundo com degradê por causa do corte: a cor cheia é a última.
      const degrade = estilo.backgroundImage.match(/rgb\([^)]*\)/g)?.at(-1);
      if (degrade) return numeros(degrade);
      const cor = numeros(estilo.backgroundColor);
      if (cor.length === 3 || cor[3] === 1) return cor;
    }
    return numeros(getComputedStyle(document.documentElement).backgroundColor);
  };
  const baixos: string[] = [];
  const andar = document.createTreeWalker(document.body, NodeFilter.SHOW_TEXT);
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
        const alvo = e.matches('input[type="checkbox"], input[type="radio"]') ? (e.closest('label') ?? e) : e;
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

const MODOS: Record<string, (resumo: Locator) => Promise<void>> = {
  mouse: resumo => resumo.click(),
  toque: resumo => resumo.tap(),
  teclado: async resumo => {
    await resumo.focus();
    await resumo.press('Enter');
  },
};

for (const width of [360, 1280]) {
  for (const [modo, acionar] of Object.entries(MODOS)) {
    test.describe(`${width} px, ${modo}`, () => {
      test.use({ viewport: { width, height: 800 }, hasTouch: modo === 'toque' });

      test('cada palavra do relatório abre e fecha a sua explicação', async ({ page }) => {
        await abrir(page, TELAS.relatorio);
        const numeros = page.getByRole('region', { name: 'Números principais' });
        const resumos: Record<string, Locator> = {
          saldo: page.locator('summary', { hasText: 'Saldo: o que é' }),
          sessao: page.locator('summary', { hasText: 'Sessão: o que é' }),
          certeza: page.locator('summary', { hasText: 'Certeza alta' }).first(),
        };
        for (const { id, nome, significado } of completo.numeros) {
          const linha = numeros.locator('summary').filter({ has: page.getByText(nome, { exact: true }) });
          // O básico está escrito sem abrir nada.
          await expect(linha.getByText(significado)).toBeVisible();
          resumos[id] = linha;
        }
        expect(Object.keys(resumos).toSorted()).toEqual(completo.explicacoes.map(e => e.id).toSorted());

        for (const [id, resumo] of Object.entries(resumos)) {
          const exemplo = completo.explicacoes.find(e => e.id === id)?.exemplo ?? id;
          const aberto = resumo.locator('..').getByText(exemplo);
          await expect(aberto, id).toBeHidden();
          await acionar(resumo);
          await expect(aberto, id).toBeVisible();
          await acionar(resumo);
          await expect(aberto, id).toBeHidden();
        }
      });
    });
  }
}

for (const [modo, acionar] of Object.entries(MODOS)) {
  test.describe(`360 px, ${modo}`, () => {
    test.use({ viewport: { width: 360, height: 800 }, hasTouch: modo === 'toque' });

    test('o treino dos outros pontos abre e fecha', async ({ page }) => {
      await abrir(page, TELAS.relatorio);
      const { treino } = completo.consertar[1] ?? {};
      const resumo = page.locator('summary', { hasText: `Treino: ${treino?.titulo}` });
      const frase = page.getByText(treino?.frase ?? '?');
      await expect(frase).toBeHidden();
      await acionar(resumo);
      await expect(frase).toBeVisible();
      await acionar(resumo);
      await expect(frase).toBeHidden();
    });
  });
}

for (const tela of ['relatorio', 'relatorio-longo', 'poucas'] as const) {
  test(`${tela}: só com as últimas 20, também cabe e se lê`, async ({ page }) => {
    await abrir(page, TELAS[tela]);
    await page.getByRole('radio', { name: 'Últimas 20' }).check();
    await expect(page.getByRole('region', { name: 'Mapas' })).toContainText('Últimas 20 partidas.');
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
  await page.getByRole('radio', { name: 'Todas as 180' }).focus();
  for (const quantas of [100, 50, 20]) {
    await page.keyboard.press('ArrowDown');
    await expect(page.getByRole('radio', { name: `Últimas ${quantas}` })).toBeFocused();
    await expect(page.getByRole('region', { name: 'Escolha as partidas' }).getByRole('status')).toContainText(
      `${quantas} partidas`,
    );
  }
  const alturas = await page
    .getByRole('group', { name: 'De quais partidas mostrar os números' })
    .locator('label')
    .evaluateAll(rotulos => rotulos.map(r => r.getBoundingClientRect().height));
  expect(Math.min(...alturas)).toBeGreaterThanOrEqual(44);
  await page.reload();
  await expect(page.getByRole('radio', { name: 'Últimas 20' })).toBeChecked();
  await expect(page.getByRole('region', { name: 'Números principais' })).toContainText('Últimas 20 partidas.');
});

test('as barras dos mapas começam todas no mesmo ponto', async ({ page }) => {
  await abrir(page, TELAS.relatorio);
  for (const width of [390, 1280]) {
    await page.setViewportSize({ width, height: 900 });
    const inicios = await page
      .getByRole('region', { name: 'Mapas' })
      .locator('li [class*="barra"]')
      .evaluateAll(barras => barras.map(b => Math.round(b.getBoundingClientRect().left)));
    expect(inicios.length).toBeGreaterThan(1);
    // No computador a lista tem duas colunas.
    expect(new Set(inicios).size, `${width} px`).toBe(width < 1000 ? 1 : 2);
  }
});

for (const [tela, ponto] of [
  ['relatorio', completo.consertar[0] as Ponto],
  ['relatorio-maior-conselho', duelosNaDefesa],
] as const) {
  test(`${tela}: em 360 px, o primeiro ponto mostra título, custo e treino sem rolar`, async ({ page }) => {
    await page.setViewportSize({ width: 360, height: 740 });
    await abrir(page, TELAS[tela]);
    const ordem = page.getByRole('region', { name: ponto.titulo });
    for (const texto of [ponto.titulo, ponto.efeito, ponto.treino?.curta ?? '?']) {
      await expect(ordem.getByText(texto, { exact: true })).toBeInViewport({ ratio: 1 });
    }
  });
}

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
  test(`${endereco}: a barra em destaque tem a cor de ${sinal}`, async ({ page }) => {
    await abrir(page, endereco);
    const barra = page.locator('figure [class*="destaque"]');
    const cor = await barra.evaluate((b, nome) => {
      const amostra = document.createElement('i');
      amostra.style.color = `var(--cor-${nome})`;
      b.append(amostra);
      return getComputedStyle(amostra).color;
    }, sinal);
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
    const desenhos = page.getByRole('region', { name: 'Lugares para rever' }).getByRole('img');
    await expect(desenhos).toHaveCount(completo.lugares.length);
    for (const medidas of await desenhos.evaluateAll(svgs =>
      svgs.map(svg => {
        const escala = (svg as SVGSVGElement).getScreenCTM()?.a ?? 0;
        const ponto = (qual: string) =>
          escala * parseFloat(getComputedStyle(svg.querySelector(`[class*="${qual}"]`) as Element).strokeWidth);
        const letra = svg.querySelector('text') as SVGTextElement;
        return {
          mortes: ponto('mortes'),
          outras: ponto('outras'),
          letra: escala * parseFloat(getComputedStyle(letra).fontSize),
          altura: svg.getBoundingClientRect().height,
        };
      }),
    )) {
      expect(medidas.mortes).toBeGreaterThanOrEqual(7);
      expect(medidas.outras).toBeGreaterThanOrEqual(3);
      expect(medidas.mortes).toBeGreaterThan(1.8 * medidas.outras);
      expect(medidas.letra).toBeGreaterThanOrEqual(16);
      // O mapa inteiro cabe na tela
      expect(medidas.altura).toBeLessThanOrEqual(600);
    }
  });
}

test('nas armas, cada medida fica na mesma coluna, abra a linha ou não', async ({ page }) => {
  await abrir(page, TELAS.relatorio);
  for (const width of [360, 1280]) {
    await page.setViewportSize({ width, height: 800 });
    const duelos = await page
      .getByRole('region', { name: 'Armas' })
      .getByRole('listitem')
      .evaluateAll(linhas =>
        linhas.map(li => {
          const { left, width: largura } = (li.querySelector('[class*="medida"]') as Element).getBoundingClientRect();
          return `${Math.round(left)} ${Math.round(largura)}`;
        }),
      );
    expect(duelos.length, `${width} px`).toBe(completo.melhorArma.armas.length);
    expect(new Set(duelos).size, `${width} px`).toBe(1);
  }
});

test('a frase da distância cabe em 360 px, em até três linhas', async ({ page }) => {
  await page.setViewportSize({ width: 360, height: 800 });
  await abrir(page, TELAS.relatorio);
  const frase = page.getByRole('region', { name: 'Armas' }).getByText(completo.melhorArma.distancia?.frase ?? '?');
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
  const nomes = mapas.locator('li b').filter({ hasNotText: /\dV/ });
  await expect(nomes).toHaveCount(completo.mapas.lista.length);
  const linhas = await nomes.evaluateAll(bs => bs.map(b => b.getClientRects().length));
  expect(new Set(linhas)).toEqual(new Set([1]));
});

for (const width of [360, 1280]) {
  test(`${width} px: o veredito de cada número começa sempre no mesmo lugar`, async ({ page }) => {
    await page.setViewportSize({ width, height: 800 });
    await abrir(page, TELAS.relatorio);
    await page.getByRole('radio', { name: 'Últimas 20' }).check();
    const linhas = page.getByRole('region', { name: 'Números principais' }).locator('summary');
    await expect(linhas).toHaveCount(8);
    const lugares = await linhas.evaluateAll(resumos =>
      resumos.map(resumo => {
        const { left, right } = resumo.getBoundingClientRect();
        const marcas = [...resumo.querySelectorAll('svg')].map(m => Math.round(m.getBoundingClientRect().left - left));
        const mais = document.createRange();
        mais.selectNodeContents(resumo);
        return {
          coluna: Math.round(left),
          marcas: marcas.join(),
          cabe: mais.getBoundingClientRect().right <= right + 9,
        };
      }),
    );
    // Contra a média e contra o de sempre, as duas marcas ficam uma embaixo da outra.
    expect(new Set(lugares.map(l => l.marcas)).size).toBe(1);
    const [media, sempre] = (lugares[0]?.marcas ?? '').split(',');
    expect(sempre).toBe(media);
    expect(lugares.every(l => l.cabe)).toBe(true);
    expect(new Set(lugares.map(l => l.coluna)).size).toBe(width < 1000 ? 1 : 2);
  });
}

test('sem redução de movimento o plano vermelho abre; com ela, aparece na hora', async ({ page }) => {
  const animacoes = () => page.evaluate(() => document.getAnimations().length);
  const animado = () =>
    page
      .getByRole('region', { name: 'Aqueça antes da primeira' })
      .evaluate(e => getComputedStyle(e).animationName !== 'none');
  await page.goto(TELAS.relatorio);
  expect(await animado()).toBe(true);
  await page.emulateMedia({ reducedMotion: 'reduce' });
  expect(await animado()).toBe(false);
  expect(await animacoes()).toBe(0);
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
