import { expect, it } from 'vitest';
import { caminhoDoPonto, lerRota } from './rota';

it('lê cada endereço', () => {
  expect(lerRota('/')).toEqual({ tela: 'entrada' });
  expect(lerRota('/relatorio/')).toEqual({ tela: 'relatorio' });
  expect(lerRota('/evolucao')).toEqual({ tela: 'evolucao' });
  expect(lerRota('/ponto/primeira-da-sessao')).toEqual({ tela: 'ponto', id: 'primeira-da-sessao' });
});

it.each(['/nada', '/ponto', '/ponto/a/b', '/relatorio/x', '/ponto/%E0%A4%A'])('%s não existe', caminho => {
  expect(lerRota(caminho)).toEqual({ tela: 'desconhecida' });
});

it('o id do ponto vai e volta do endereço', () => {
  expect(lerRota(caminhoDoPonto('mapa/íon #1'))).toEqual({ tela: 'ponto', id: 'mapa/íon #1' });
});
