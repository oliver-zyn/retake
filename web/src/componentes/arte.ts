// A arte da Riot fica toda em src/arte. Sem a pasta, ou sem um arquivo dela, a tela usa a silhueta e só o nome da arma.
const ARQUIVOS = import.meta.glob<string>('../arte/*/*.webp', { eager: true, query: '?url', import: 'default' });

/** "KAY/O" vira "kayo". */
const arquivoDe = (nome: string) => nome.toLowerCase().replaceAll(/[^a-z0-9]/g, '');

const achar = (pasta: 'agentes' | 'armas') => (nome: string) => ARQUIVOS[`../arte/${pasta}/${arquivoDe(nome)}.webp`];

export const retratoDe = achar('agentes');
export const imagemDaArma = achar('armas');
export const temArte = Object.keys(ARQUIVOS).length > 0;
