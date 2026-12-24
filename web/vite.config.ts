import react from '@vitejs/plugin-react';
import { defineConfig } from 'vitest/config';

export default defineConfig({
  plugins: [react()],
  // Fonte embutida no CSS não entra em cache sozinha e atrasa a primeira pintura.
  build: { assetsInlineLimit: 0 },
  // Com "npm run dev:api", as telas falam com o servidor de verdade.
  server: { proxy: { '/api': 'http://localhost:3284' } },
  test: {
    environment: 'jsdom',
    include: ['src/**/*.teste.{ts,tsx}'],
    setupFiles: ['./src/testes.ts'],
    env: { TZ: 'America/Sao_Paulo' },
    css: { modules: { classNameStrategy: 'non-scoped' } },
  },
});
