import type { Conta } from './dados';

/** Aceita espaço em volta do #, comum em quem copia do jogo. */
export function lerConta(texto: string): { conta: Conta } | { erro: string } {
  const conta = texto.trim().replace(/\s*#\s*/, '#');
  if (/^[^#]{3,16}#[^\s#]{3,5}$/.test(conta)) return { conta };
  if (conta && !conta.includes('#')) return { erro: 'Falta a tag. Escreva como aparece no jogo: nick#tag.' };
  return { erro: 'Escreva o nick e a tag, como aparecem no jogo: nick#tag.' };
}
