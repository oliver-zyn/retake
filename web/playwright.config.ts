import { rmSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { defineConfig } from '@playwright/test';

/** Portas próprias, para não testar sem querer outro servidor já aberto na máquina. PORTA_E2E muda as três. */
const DEV = Number(process.env.PORTA_E2E ?? 3283);
const SERVIDOR = DEV + 1;
export const HENRIK_DE_MENTIRA = DEV + 10_011;

/** De quanto em quanto tempo o servidor do teste aceita buscar de novo as partidas de um jogador. */
export const SEGUNDOS_ENTRE_BUSCAS = 5;

const dotnet = (projeto: string, resto = '') =>
  `dotnet run --no-build -c Release -p:Telas=false --project ../${projeto} ${resto}`;

// Os trabalhadores também leem este arquivo, com o servidor já de pé.
const dados = join(tmpdir(), `retake-e2e-${DEV}`);
if (process.env.TEST_WORKER_INDEX === undefined) rmSync(dados, { recursive: true, force: true });

export default defineConfig({
  testDir: './e2e',
  fullyParallel: true,
  forbidOnly: Boolean(process.env.CI),
  reporter: process.env.CI ? 'github' : 'list',
  use: { channel: 'chrome', locale: 'pt-BR', timezoneId: 'America/Sao_Paulo' },
  projects: [
    // O caminho completo roda no que vai para o ar; os estados só existem no servidor de desenvolvimento.
    {
      name: 'caminho',
      testMatch: 'caminho.spec.ts',
      // Uma busca de 200 partidas leva uns 10 segundos, e elas esperam uma pela outra.
      timeout: 120_000,
      expect: { timeout: 40_000 },
      use: { baseURL: `http://localhost:${SERVIDOR}` },
    },
    { name: 'estados', testMatch: 'estados.spec.ts', use: { baseURL: `http://localhost:${DEV}` } },
  ],
  webServer: [
    { command: `npx vite --port ${DEV} --strictPort`, port: DEV },
    { command: dotnet('testes/Retake.DeMentira', String(HENRIK_DE_MENTIRA)), port: HENRIK_DE_MENTIRA },
    {
      command: dotnet('src/Retake.Api'),
      port: SERVIDOR,
      env: {
        PORT: String(SERVIDOR),
        DADOS: dados,
        HENRIK_API_URL: `http://localhost:${HENRIK_DE_MENTIRA}`,
        HENRIK_API_KEY: 'chave-de-mentira',
        CONSULTAS_POR_MINUTO: '1000',
        SEGUNDOS_ENTRE_BUSCAS: String(SEGUNDOS_ENTRE_BUSCAS),
        // Cada teste diz que vem de um IP: o limite de nicks é de verdade.
        TRUST_PROXY: '1',
      },
    },
  ],
});
