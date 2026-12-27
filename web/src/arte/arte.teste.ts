// Fica junto das imagens: quem apaga a pasta apaga também o que as confere.
import { expect, it } from 'vitest';
import { imagemDaArma, retratoDe, temArte } from '../componentes/arte';
import { completo } from '../dados/exemplos/relatorio';

it.each(['Killjoy', 'KAY/O'])('%s tem retrato, com o nome escrito como o jogo escreve', agente => {
  expect(retratoDe(agente)).toMatch(/\.webp/);
});

it('toda arma do exemplo tem desenho, e o que não existe não quebra', () => {
  expect(temArte).toBe(true);
  for (const { arma } of completo.melhorArma.armas) expect(imagemDaArma(arma)).toMatch(/\.webp/);
  expect(imagemDaArma('Arma Nova')).toBeUndefined();
  expect(retratoDe('Zzyzx')).toBeUndefined();
});
