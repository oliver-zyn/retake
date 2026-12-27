import type { Page, Response } from '@playwright/test';
import { HENRIK_DE_MENTIRA, SEGUNDOS_ENTRE_BUSCAS } from '../playwright.config';
import { expect, test } from './teste';

// Cada teste usa um nick só dele e, para o limite de nicks por hora, um IP só dele.
test.use({
  // oxlint-disable-next-line no-empty-pattern -- o Playwright exige as chaves
  extraHTTPHeaders: async ({}, usar, { testId }) => {
    const n = [...testId].reduce((soma, letra) => (soma * 31 + letra.charCodeAt(0)) % 65_000, 7);
    await usar({ 'X-Forwarded-For': `10.0.${n >> 8}.${n & 255}` });
  },
});

/** A última resposta sobre o jogador que cada página recebeu: é o que está na tela. */
const respostas = new WeakMap<Page, Response>();
test.beforeEach(({ page }) => {
  page.on('response', resposta => {
    if (/\/api\/(analisar|painel|atualizar)$/.test(resposta.url())) respostas.set(page, resposta);
  });
});

const titulo = (page: Page) => page.getByRole('heading', { level: 1 });

async function analisar(page: Page, nick: string) {
  await page.goto('/');
  await page.getByLabel('Seu nick e tag').fill(nick);
  await page.getByRole('checkbox').check();
  await page.getByRole('button', { name: 'Analisar minhas partidas' }).click();
}

async function naHenrik(page: Page, acao: string) {
  const resposta = await page.request.get(`http://localhost:${HENRIK_DE_MENTIRA}/controle/${acao}`);
  expect(resposta.ok()).toBe(true);
}

/** Com o relatório inteiro, a data e o botão ficam no nick. */
const abrirNick = (page: Page, nick: string) => page.getByRole('banner').getByRole('button', { name: nick }).click();
const fechar = (page: Page) => page.getByRole('dialog').getByRole('button', { name: 'Fechar' }).click();

async function buscarNovas(page: Page) {
  const botao = page.getByRole('button', { name: 'Buscar partidas novas' });
  // Abrir a página também busca, se a última já faz tempo. O prazo conta de quando essa termina, na hora do servidor.
  await expect(botao).toBeEnabled();
  const painel = await respostas.get(page)?.json();
  const liberada = Date.parse(painel.consulta.atualizacao.em) + SEGUNDOS_ENTRE_BUSCAS * 1000;
  // Os 100 ms cobrem só o arredondamento da data.
  await page.waitForTimeout(Math.max(0, liberada - Date.now()) + 100);
  await botao.click();
}

test('do nick novo à prova de um ponto, e apagar tudo', async ({ page, context }) => {
  // Sem segurar, numa máquina lenta a busca acaba antes de o relatório parcial ficar pronto.
  await naHenrik(page, 'segurar?nick=Exemplo%20Um%230000&partidas=150');
  await analisar(page, 'Exemplo Um#0000');

  await expect(titulo(page)).toHaveText('Baixando suas partidas');
  await expect(page.getByRole('progressbar')).toBeVisible();
  await expect(page.getByRole('heading', { name: 'O que já dá para ver' })).toBeVisible();
  await page.getByRole('button', { name: /^Abrir com 1\d0 partidas$/ }).click();
  await expect(page.getByText(/A busca continua/)).toBeVisible();
  await naHenrik(page, 'soltar?nick=Exemplo%20Um%230000');
  await expect(page.getByText(/A busca continua/)).toBeHidden();
  await abrirNick(page, 'Exemplo Um#0000');
  await expect(page.getByText(/^200 ranked, /)).toBeVisible();
  await expect(page.getByText(/^Partidas buscadas hoje/)).toBeVisible();
  await fechar(page);
  await page.getByRole('button', { name: 'Como contamos' }).click();
  await expect(
    page.getByText(/dos tiros que acertaram quem você matou com ela, quantos foram na cabeça/),
  ).toBeVisible();
  await fechar(page);
  await expect(page).toHaveURL('/relatorio');

  // Trocar de corte não pede nada ao servidor.
  const pedidos: string[] = [];
  page.on('request', pedido => pedidos.push(pedido.url()));
  const doCorte = page.getByRole('region', { name: 'Seus números' }).getByRole('status');
  for (const quantas of [100, 50, 20]) {
    await page.getByRole('radio', { name: `Últimas ${quantas}` }).check();
    await expect(doCorte).toContainText(`${quantas} partidas, `);
  }
  await page.getByRole('radio', { name: 'Todas' }).check();
  await expect(doCorte).toBeEmpty();
  expect(pedidos).toEqual([]);

  // Abrir a prova lá embaixo e voltar devolve a mesma altura e o mesmo foco.
  const ponto = page.locator('main [data-ponto]').last();
  await ponto.scrollIntoViewIfNeeded();
  const altura = await page.evaluate(() => scrollY);
  expect(altura).toBeGreaterThan(0);
  await ponto.click();
  await page.getByRole('link', { name: 'Ver a prova' }).click();
  await expect(page).toHaveURL(/\/ponto\//);
  expect(await page.evaluate(() => scrollY)).toBe(0);
  await page.getByRole('link', { name: 'Voltar ao relatório' }).click();
  await expect(ponto).toBeFocused();
  await expect.poll(() => page.evaluate(() => scrollY)).toBe(altura);

  await page.locator('[data-ponto="primeira-da-sessao"]').click();
  await page.getByRole('link', { name: 'Ver a prova' }).click();
  await expect(page.getByRole('heading', { name: 'Testamos se é verdade' })).toBeVisible();

  // Quem guardou o endereço da evolução, que não existe mais, cai no relatório, já com a partida nova.
  await naHenrik(page, 'jogar?nick=Exemplo%20Um%230000');
  await page.goto('/evolucao');
  await expect(page).toHaveURL('/relatorio');
  await abrirNick(page, 'Exemplo Um#0000');
  await buscarNovas(page);
  await expect(page.getByText(/^Busca feita/)).toBeVisible();
  await fechar(page);

  await page.getByRole('button', { name: 'Apagar meus dados' }).click();
  await page.getByRole('button', { name: /Apagar tudo/ }).click();
  await expect(page.getByText(/Dados apagados/)).toBeVisible();
  expect(await page.evaluate(() => localStorage.length + sessionStorage.length)).toBe(0);
  expect(await context.cookies()).toEqual([]);
  await page.goto('/relatorio');
  await expect(page.getByLabel('Seu nick e tag')).toHaveValue('');
});

test('só com o teclado: erro, correção e nick que não existe', async ({ page }) => {
  await page.goto('/');
  // A página carrega antes de a tela ser desenhada, e um Tab na página vazia não leva a lugar nenhum.
  await expect(titulo(page)).toBeVisible();
  await page.keyboard.press('Tab');
  await expect(page.getByRole('link', { name: 'Pular para o conteúdo' })).toBeFocused();
  await page.keyboard.press('Tab');
  await page.keyboard.press('Tab');
  await page.keyboard.type('Ninguem');
  await page.keyboard.press('Enter');
  await expect(page.getByText(/Falta a tag/)).toBeVisible();
  await page.keyboard.press('End');
  await page.keyboard.type('#0000');
  await page.keyboard.press('Tab');
  await page.keyboard.press('Space');
  await page.keyboard.press('Enter');
  await expect(titulo(page)).toHaveText('Esse nick não existe');
  await expect(page.getByLabel('Seu nick e tag')).toBeFocused();
});

for (const { nick, diz } of [
  { nick: 'Sessenta#0000', diz: /Você tem 60 ranked no histórico.*Jogue mais 40 e volte/ },
  { nick: 'Novato#0000', diz: /Você tem 12 ranked no histórico.*Jogue mais 88 e volte/ },
  { nick: 'Zerado#0000', diz: /Não achamos nenhuma ranked/ },
]) {
  test(`${nick} ainda não tem conselho e sabe o que fazer`, async ({ page }) => {
    await analisar(page, nick);
    await expect(titulo(page)).toHaveText('Ainda não dá para dar conselho');
    await expect(page.getByText(diz)).toBeVisible();
    // Quantas faltam se diz uma vez só.
    await expect(page.getByText(/para os conselhos/)).toHaveCount(0);
    await buscarNovas(page);
    await expect(page.getByText(/^Busca feita/)).toBeVisible();
  });
}

test('com a HenrikDev fora, quem tem relatório vê o último, com a data', async ({ page }) => {
  await analisar(page, 'Sessenta Dois#0000');
  await expect(titulo(page)).toHaveText('Ainda não dá para dar conselho');
  await naHenrik(page, 'fora?nick=Sessenta%20Dois%230000&sim=1');
  await buscarNovas(page);
  await expect(page.getByText(/não responde desde as .* Este é o último relatório, .* buscadas hoje/)).toBeVisible();
  await expect(page.getByText(/Você tem 60 ranked/)).toBeVisible();
});

test('com a HenrikDev fora, quem chega agora vê o que houve', async ({ page }) => {
  await analisar(page, 'Caido#0000');
  await expect(titulo(page)).toHaveText('A fonte das partidas caiu');
  await expect(page.getByText(/O problema não é o seu nick/)).toBeVisible();
});

test.describe('limites', () => {
  test.use({ erroEsperado: /status of (403|429)/ });

  test('nicks novos demais na mesma hora: diz quando dá para tentar', async ({ page }) => {
    await page.goto('/');
    await page.getByRole('checkbox').check();
    for (let i = 0; i < 5; i++) {
      await page.getByLabel('Seu nick e tag').fill(`Ninguem ${i}#0000`);
      await page.keyboard.press('Enter');
      await expect(page.getByText(`com o nick Ninguem ${i}#0000`)).toBeVisible();
    }
    await page.getByLabel('Seu nick e tag').fill('Ninguem 5#0000');
    await page.keyboard.press('Enter');
    await expect(page.getByText(/vários nicks novos na última hora.*daqui a 60 minutos/)).toBeVisible();
  });

  test('sem a autorização deste navegador, volta para a entrada com o nick', async ({ page }) => {
    await page.goto('/');
    await page.evaluate(() => localStorage.setItem('retake-conta', 'Alguem#0000'));
    await page.goto('/relatorio');
    await expect(page.getByText(/este navegador ainda não autorizou/)).toBeVisible();
    await expect(page.getByLabel('Seu nick e tag')).toHaveValue('Alguem#0000');
  });
});

test('o nick mais largo possível não faz a página rolar de lado', async ({ page }) => {
  await analisar(page, 'MMMMMMMMMMMMMMMM#WWWWW');
  await expect(page.getByText(/Você tem 12 ranked/)).toBeVisible();
  await page.getByText('Apagar meus dados').click();
  await expect(page.getByRole('button', { name: /Apagar tudo/ })).toBeVisible();
  for (const width of [360, 390, 1280]) {
    await page.setViewportSize({ width, height: 900 });
    expect(await page.evaluate(() => document.documentElement.scrollWidth), `${width} px`).toBe(width);
  }
});

test('o estado de exemplo não abre pelo endereço fora do desenvolvimento', async ({ page }) => {
  await page.goto('/relatorio?estado=nada');
  await expect(page.getByLabel('Seu nick e tag')).toBeVisible();
});
