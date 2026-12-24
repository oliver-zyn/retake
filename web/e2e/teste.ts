import { expect, test as base } from '@playwright/test';

/** Todo teste falha se a página escrever um erro no console. */
export const test = base.extend<{ semErros: void }>({
  semErros: [
    async ({ page }, usar) => {
      const erros: string[] = [];
      page.on('console', mensagem => mensagem.type() === 'error' && erros.push(mensagem.text()));
      page.on('pageerror', erro => erros.push(erro.message));
      await usar();
      expect(erros).toEqual([]);
    },
    { auto: true },
  ],
});

export { expect };
