import { expect, test as base } from '@playwright/test';

/** Todo teste falha se a página escrever um erro no console, a não ser os que ele diz esperar. */
export const test = base.extend<{ erroEsperado: RegExp | null; semErros: void }>({
  erroEsperado: [null, { option: true }],
  semErros: [
    async ({ page, erroEsperado }, usar) => {
      const erros: string[] = [];
      const anotar = (texto: string) => !erroEsperado?.test(texto) && erros.push(texto);
      page.on('console', mensagem => mensagem.type() === 'error' && anotar(mensagem.text()));
      page.on('pageerror', erro => anotar(erro.message));
      await usar();
      expect(erros).toEqual([]);
    },
    { auto: true },
  ],
});

export { expect };
