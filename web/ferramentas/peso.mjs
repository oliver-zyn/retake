// Soma o que a primeira abertura do relatório baixa, comprimido, e falha acima do limite ou se um exemplo do
// desenvolvimento foi parar no pacote. A arte fica fora da soma: cada tela só baixa as imagens que mostra.
import { readdirSync, readFileSync } from 'node:fs';
import { join } from 'node:path';
import { gzipSync } from 'node:zlib';

const LIMITE_KB = 200;
const LIMITE_POR_IMAGEM_KB = 16;
const pasta = join(import.meta.dirname, '../dist');

const arquivos = readdirSync(pasta, { recursive: true, withFileTypes: true })
  .filter(item => item.isFile() && !item.name.endsWith('.txt'))
  .map(item => {
    const conteudo = readFileSync(join(item.parentPath, item.name));
    // Letra e imagem já são comprimidas.
    const bytes = /\.(woff2|webp)$/.test(item.name) ? conteudo.length : gzipSync(conteudo).length;
    return { nome: item.name, kb: bytes / 1024 };
  })
  .toSorted((a, b) => b.kb - a.kb);

const ehImagem = ({ nome }) => nome.endsWith('.webp');
const imagens = arquivos.filter(ehImagem);
const deTodos = arquivos.filter(arquivo => !ehImagem(arquivo));
const somar = lista => lista.reduce((soma, { kb }) => soma + kb, 0);

const total = somar(deTodos);
for (const { nome, kb } of deTodos) console.log(`${kb.toFixed(1).padStart(7)} KB  ${nome}`);
console.log(`${total.toFixed(1).padStart(7)} KB  total (limite de ${LIMITE_KB} KB)`);
console.log(`${somar(imagens).toFixed(1).padStart(7)} KB  em ${imagens.length} imagens, baixadas só quando aparecem`);
if (total > LIMITE_KB) process.exit(1);

const pesadas = imagens.filter(({ kb }) => kb > LIMITE_POR_IMAGEM_KB);
if (pesadas.length > 0) {
  console.error(`Acima de ${LIMITE_POR_IMAGEM_KB} KB: ${pesadas.map(({ nome }) => nome).join(', ')}`);
  process.exit(1);
}

const comExemplo = readdirSync(join(pasta, 'assets')).filter(
  nome => nome.endsWith('.js') && readFileSync(join(pasta, 'assets', nome), 'utf8').includes('retake-exemplo'),
);
if (comExemplo.length > 0) {
  console.error(`Exemplos no pacote: ${comExemplo.join(', ')}`);
  process.exit(1);
}
