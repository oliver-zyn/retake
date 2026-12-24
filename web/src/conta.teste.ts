import { expect, it } from 'vitest';
import { lerConta } from './conta';

it.each(['Exemplo#0000', '  Exemplo#0000 ', 'Exemplo # 0000'])('aceita "%s"', texto => {
  expect(lerConta(texto)).toEqual({ conta: 'Exemplo#0000' });
});

it('aceita espaço e acento no nick', () => {
  expect(lerConta('Zé do Pão#BR1')).toEqual({ conta: 'Zé do Pão#BR1' });
});

it('diz que falta a tag quando não há #', () => {
  expect(lerConta('Exemplo')).toEqual({ erro: expect.stringContaining('Falta a tag') });
});

it.each(['', '#0000', 'Exemplo#', 'Ex#0000', 'Exemplo#00', 'Exemplo#000000', 'a#b#ccc'])('recusa "%s"', texto => {
  expect(lerConta(texto)).toEqual({ erro: expect.stringContaining('Escreva o nick e a tag') });
});
