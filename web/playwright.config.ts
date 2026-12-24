import { defineConfig } from '@playwright/test';

/** Portas próprias, para não testar sem querer outro servidor já aberto na máquina. */
const DEV = 3283;
const PRODUCAO = 3284;

export default defineConfig({
  testDir: './e2e',
  fullyParallel: true,
  forbidOnly: Boolean(process.env.CI),
  reporter: process.env.CI ? 'github' : 'list',
  use: { channel: 'chrome', locale: 'pt-BR', timezoneId: 'America/Sao_Paulo' },
  projects: [
    // O caminho completo roda no que vai para o ar; os estados só existem no servidor de desenvolvimento.
    { name: 'caminho', testMatch: 'caminho.spec.ts', use: { baseURL: `http://localhost:${PRODUCAO}` } },
    { name: 'estados', testMatch: 'estados.spec.ts', use: { baseURL: `http://localhost:${DEV}` } },
  ],
  webServer: [
    { command: `npx vite preview --port ${PRODUCAO} --strictPort`, port: PRODUCAO },
    { command: `npx vite --port ${DEV} --strictPort`, port: DEV },
  ],
});
