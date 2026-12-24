// Soma o que a primeira abertura do relatório baixa, comprimido, e falha acima do limite ou se um exemplo do
// desenvolvimento foi parar no pacote.
import { readdirSync, readFileSync } from 'node:fs';
import { join } from 'node:path';
import { gzipSync } from 'node:zlib';

const LIMITE_KB = 200;
const pasta = join(import.meta.dirname, '../dist');

const arquivos = readdirSync(pasta, { recursive: true, withFileTypes: true })
  .filter(item => item.isFile() && !item.name.endsWith('.txt'))
  .map(item => {
    const conteudo = readFileSync(join(item.parentPath, item.name));
    // woff2 já é comprimido.
    const bytes = item.name.endsWith('.woff2') ? conteudo.length : gzipSync(conteudo).length;
    return { nome: item.name, kb: bytes / 1024 };
  })
  .toSorted((a, b) => b.kb - a.kb);

const total = arquivos.reduce((soma, { kb }) => soma + kb, 0);
for (const { nome, kb } of arquivos) console.log(`${kb.toFixed(1).padStart(7)} KB  ${nome}`);
console.log(`${total.toFixed(1).padStart(7)} KB  total (limite de ${LIMITE_KB} KB)`);
if (total > LIMITE_KB) process.exit(1);

const comExemplo = readdirSync(join(pasta, 'assets')).filter(
  nome => nome.endsWith('.js') && readFileSync(join(pasta, 'assets', nome), 'utf8').includes('retake-exemplo'),
);
if (comExemplo.length > 0) {
  console.error(`Exemplos no pacote: ${comExemplo.join(', ')}`);
  process.exit(1);
}
