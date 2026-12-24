import { expect, test } from './teste';

test('entrada, relatório, ponto, evolução e de volta', async ({ page }) => {
  await page.goto('/');
  await page.getByLabel('Seu nick e tag').fill('Exemplo#0000');
  await page.getByRole('checkbox').check();
  await page.getByRole('button', { name: 'Analisar minhas partidas' }).click();

  await expect(page.getByRole('heading', { level: 1 })).toContainText('para os conselhos');
  await expect(page.getByRole('heading', { name: 'O que já dá para ver' })).toBeVisible();
  await page.getByRole('button', { name: /^Abrir com 1\d0 partidas$/ }).click({ timeout: 15_000 });
  await expect(page.getByText(/A busca continua/)).toBeVisible();
  await expect(page.getByText(/A busca continua/)).toBeHidden({ timeout: 15_000 });
  await expect(page.getByRole('heading', { level: 1 })).toHaveText('Aqueça antes da primeira', { timeout: 15_000 });
  await expect(page).toHaveURL('/relatorio');

  // Abrir a prova lá embaixo e voltar devolve a mesma altura e o mesmo foco.
  const prova = page.getByRole('link', { name: /Ver a prova.*Killjoy/ });
  await prova.scrollIntoViewIfNeeded();
  const altura = await page.evaluate(() => scrollY);
  expect(altura).toBeGreaterThan(0);
  await prova.click();
  await expect(page.getByRole('heading', { level: 1 })).toHaveText('Killjoy');
  expect(await page.evaluate(() => scrollY)).toBe(0);
  await page.getByRole('link', { name: 'Voltar ao relatório' }).click();
  await expect(prova).toBeFocused();
  await expect.poll(() => page.evaluate(() => scrollY)).toBe(altura);

  await page.getByRole('link', { name: 'Ver a prova e o treino' }).click();
  await expect(page).toHaveURL('/ponto/primeira-da-sessao');
  await page.getByRole('button', { name: 'Assumir a meta' }).click();
  await page.getByRole('link', { name: 'Acompanhar em Evolução' }).click();
  await expect(page).toHaveURL('/evolucao');
  await expect(page.getByText('8/20')).toBeVisible();

  await page.reload();
  await expect(page.getByText('8/20')).toBeVisible();
  await page.getByRole('link', { name: 'Rever a prova' }).click();
  await expect(page.getByText('Meta assumida.')).toBeVisible();
});

test('só com o teclado: erro, correção e nick que não existe', async ({ page }) => {
  await page.goto('/');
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
  await expect(page.getByRole('heading', { level: 1 })).toHaveText('Esse nick não existe');
  await expect(page.getByLabel('Seu nick e tag')).toBeFocused();
});

test('apagar os dados não deixa nada no navegador', async ({ page }) => {
  await page.goto('/');
  await page.evaluate(() => localStorage.setItem('retake-conta', 'Exemplo#0000'));
  await page.goto('/ponto/primeira-da-sessao');
  await page.getByRole('button', { name: 'Assumir a meta' }).click();
  await page.getByText('Apagar meus dados').click();
  await page.getByRole('button', { name: /Apagar tudo/ }).click();
  await expect(page.getByText(/Dados apagados/)).toBeVisible();
  expect(await page.evaluate(() => localStorage.length)).toBe(0);
  await page.goto('/relatorio');
  await expect(page.getByLabel('Seu nick e tag')).toBeVisible();
});

test('o nick mais largo possível não faz a página rolar de lado', async ({ page }) => {
  await page.goto('/');
  await page.evaluate(() => localStorage.setItem('retake-conta', 'MMMMMMMMMMMMMMMM#WWWWW'));
  await page.goto('/relatorio');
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
