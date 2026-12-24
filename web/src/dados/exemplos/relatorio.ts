// Tudo aqui é inventado: não vem de nenhum jogador nem de nenhuma partida.
import type { Margem, Mapas, Mira, Numero, Ponto, Relatorio } from '../contrato';

const SALDO =
  'Rounds a mais ou a menos que os outros nove da partida, a cada 10 partidas de cada tipo. A faixa é a margem de erro.';

export const primeiraDaSessao: Ponto = {
  id: 'primeira-da-sessao',
  titulo: 'Aqueça antes da primeira',
  frase:
    'Na primeira partida da sessão você rende menos que nas outras: cerca de 3 rounds a menos a cada 10 primeiras partidas.',
  sinal: 'fraco',
  certeza: 'alta',
  porQueNaoMais: null,
  valor: 0.4,
  referencia: 3.0,
  rotuloReferencia: 'nas outras',
  unidade: 'saldo',
  margemDaDiferenca: [-4.4, -0.9],
  custo: 0.8,
  efeito: 'Somando todas as suas partidas, custa cerca de 1 round a cada 10.',
  grafico: {
    titulo: 'Saldo por partida da sessão',
    legenda: SALDO,
    unidade: 'saldo',
    barras: [
      { rotulo: '1ª', valor: 0.4, margem: [-1.2, 1.9], partidas: 58, destaque: true },
      { rotulo: '2ª', valor: 3.6, margem: [1.8, 5.3], partidas: 47, destaque: false },
      { rotulo: '3ª', valor: 3.3, margem: [1.2, 5.5], partidas: 33, destaque: false },
      { rotulo: '4ª ou mais', valor: 2.1, margem: [0.2, 4.1], partidas: 42, destaque: false },
    ],
  },
  apoio: [
    {
      frase: 'Kills acima da média da partida.',
      valor: 0.7,
      referencia: 2.6,
      rotuloValor: 'na primeira',
      rotuloReferencia: 'nas outras',
      unidade: 'saldo',
    },
    {
      frase: 'Vitórias: 27 de 58 na primeira, 66 de 122 nas outras. Só essa diferença ainda pode ser acaso.',
      valor: 46.6,
      referencia: 54.1,
      rotuloValor: 'na primeira',
      rotuloReferencia: 'nas outras',
      unidade: 'porcento',
    },
  ],
  tentativas: [
    { teste: 'Só a metade antiga das partidas', resultado: '+0,6 na primeira, +3,4 nas outras', resistiu: true },
    { teste: 'Só a metade nova', resultado: '+0,2 na primeira, +2,7 nas outras', resistiu: true },
    { teste: 'Só com o mesmo agente', resultado: 'a diferença continua', resistiu: true },
    { teste: 'Só na mesma faixa de horário', resultado: 'a diferença continua', resistiu: true },
    { teste: 'Outras pausas entre sessões, de 30 min a 4 h', resultado: 'a diferença continua', resistiu: true },
    { teste: 'Embaralhar tudo e ver se aparece por acaso', resultado: '0,4% das vezes', resistiu: true },
  ],
  causa: {
    palpite: 'falta de aquecimento.',
    ressalva:
      'Os dados mostram que a primeira é pior, não por que ela é pior. Se você já aquece e o saldo não sobe, a causa é outra.',
  },
  treino: { titulo: '15 min de DM', frase: 'Antes da primeira ranked de cada sessão.' },
};

const agenteYoru: Ponto = {
  id: 'agente-yoru',
  titulo: 'Deixe o Yoru fora da ranked',
  frase:
    'Em 16 partidas com Yoru, você rendeu menos que com os seus outros agentes: cerca de 6 rounds a menos a cada 10 dessas partidas.',
  sinal: 'fraco',
  certeza: 'media',
  porQueNaoMais:
    'São 16 partidas, e o Yoru foi escolhido entre 7 agentes: o pior de 7 sempre parece ruim. Por enquanto, prefira os outros.',
  valor: -3.1,
  referencia: 2.6,
  rotuloReferencia: 'com os outros agentes',
  unidade: 'saldo',
  margemDaDiferenca: [-9.6, -1.8],
  custo: 0.5,
  efeito: 'Somando todas as suas partidas, custa cerca de 1 round a cada 10.',
  grafico: {
    titulo: 'Saldo por agente',
    legenda: SALDO,
    unidade: 'saldo',
    barras: [
      { rotulo: 'Killjoy', valor: 4.2, margem: [1.4, 7.1], partidas: 34, destaque: false },
      { rotulo: 'Sova', valor: 3.5, margem: [0.9, 6.2], partidas: 38, destaque: false },
      { rotulo: 'Viper', valor: 2.7, margem: [-0.6, 5.9], partidas: 25, destaque: false },
      { rotulo: 'Raze', valor: 2.2, margem: [-0.8, 5.1], partidas: 29, destaque: false },
      { rotulo: 'Skye', valor: 1.6, margem: [-2.2, 5.5], partidas: 21, destaque: false },
      { rotulo: 'Breach', valor: 0.3, margem: [-4.1, 4.6], partidas: 17, destaque: false },
      { rotulo: 'Yoru', valor: -3.1, margem: [-7.0, 0.8], partidas: 16, destaque: true },
    ],
  },
  apoio: [
    {
      frase: 'Você morre primeiro no round com mais frequência quando está de Yoru.',
      valor: 15.8,
      referencia: 8.6,
      rotuloValor: 'com o Yoru',
      rotuloReferencia: 'com os outros',
      unidade: 'porcento',
    },
  ],
  tentativas: [
    { teste: 'Só a metade antiga das partidas', resultado: '−2,4 com o Yoru', resistiu: true },
    { teste: 'Contra quem também joga de Yoru', resultado: '−2,9 contra −0,3', resistiu: true },
    { teste: 'Embaralhar, descontando os 7 agentes', resultado: 'aparece por acaso 9% das vezes', resistiu: false },
  ],
  causa: {
    palpite: 'entrar sozinho depois do teleporte.',
    ressalva: 'O FD sobe junto, mas os dados não dizem como você morreu.',
  },
  treino: { titulo: '20 min no custom', frase: 'Combine com alguém do time a volta do teleporte, um site por dia.' },
};

const posPlant: Ponto = {
  id: 'pos-plant',
  titulo: 'Pós-plant: fique de olho',
  frase: 'Depois do plant, você ganha 61,5% dos rounds; quem joga na mesma função, 64,2%.',
  sinal: 'incerto',
  certeza: 'baixa',
  porQueNaoMais: 'A diferença some quando se olha só a metade nova das partidas. Pode ser acaso.',
  valor: 61.5,
  referencia: 64.2,
  rotuloReferencia: 'mesma função',
  unidade: 'porcento',
  margemDaDiferenca: [-6.1, 0.8],
  custo: 0.3,
  efeito: 'Se não for acaso, custa menos de 1 round a cada 10 partidas.',
  grafico: null,
  apoio: [],
  tentativas: [
    { teste: 'Só a metade antiga das partidas', resultado: '58,9% contra 64,0%', resistiu: true },
    { teste: 'Só a metade nova', resultado: '64,1% contra 64,4%', resistiu: false },
  ],
  causa: null,
  treino: null,
};

export const manter: Ponto[] = [
  forte('dano', 'Dano acima da partida', 'ADR contra 138 dos outros nove. Em kills, 0,78 por round contra 0,70.', {
    valor: 149,
    referencia: 138,
    unidade: 'inteiro',
    margemDaDiferenca: [5, 17],
    certeza: 'alta',
  }),
  forte('joga-junto', 'Joga junto', 'Você trada 19,6% das mortes de aliado perto de você; os outros, 17,2%.', {
    valor: 19.6,
    referencia: 17.2,
    unidade: 'porcento',
    margemDaDiferenca: [0.7, 4.2],
    certeza: 'alta',
  }),
  forte(
    'retake',
    'Retake com o time',
    'Vence 37% dos retakes em que está vivo; os outros, 31%. Espere o time e entre.',
    {
      valor: 37.2,
      referencia: 31.1,
      unidade: 'porcento',
      margemDaDiferenca: [1.6, 10.4],
      certeza: 'alta',
    },
  ),
  forte(
    'agente-killjoy',
    'Killjoy',
    'Em 34 partidas com Killjoy, você rendeu mais que com os seus outros agentes: cerca de 3 rounds a mais a cada 10 dessas partidas.',
    {
      valor: 4.2,
      referencia: 1.6,
      unidade: 'saldo',
      margemDaDiferenca: [0.1, 5.3],
      certeza: 'media',
    },
  ),
];

function forte(
  id: string,
  titulo: string,
  frase: string,
  medida: Pick<Ponto, 'valor' | 'referencia' | 'unidade' | 'margemDaDiferenca' | 'certeza'>,
): Ponto {
  return {
    id,
    titulo,
    frase,
    sinal: 'forte',
    porQueNaoMais:
      medida.certeza === 'alta' ? null : 'Foi o melhor entre 7 agentes, e o melhor de 7 sempre parece bom.',
    rotuloReferencia: medida.unidade === 'saldo' ? 'com os outros agentes' : 'os outros nove',
    custo: 0.6,
    efeito: 'Rende cerca de 1 round a cada 10 partidas.',
    grafico: null,
    apoio: [],
    tentativas: [
      { teste: 'Só a metade antiga das partidas', resultado: 'a vantagem continua', resistiu: true },
      { teste: 'Só a metade nova', resultado: 'a vantagem continua', resistiu: true },
    ],
    causa: null,
    treino: null,
    ...medida,
  };
}

const numeros: Numero[] = [
  {
    id: 'adr',
    nome: 'ADR',
    valor: 149,
    outros: 138,
    margemDaDiferenca: [5, 17],
    maiorEMelhor: true,
    sinal: 'forte',
    certeza: 'alta',
    unidade: 'inteiro',
  },
  {
    id: 'acs',
    nome: 'ACS',
    valor: 226,
    outros: 203,
    margemDaDiferenca: [12, 34],
    maiorEMelhor: true,
    sinal: 'forte',
    certeza: 'alta',
    unidade: 'inteiro',
  },
  {
    id: 'kd',
    nome: 'K/D',
    valor: 1.07,
    outros: 0.99,
    margemDaDiferenca: [0.01, 0.15],
    maiorEMelhor: true,
    sinal: 'forte',
    certeza: 'media',
    unidade: 'razao',
  },
  {
    id: 'kast',
    nome: 'KAST',
    valor: 72.4,
    outros: 71.4,
    margemDaDiferenca: [-0.4, 2.3],
    maiorEMelhor: true,
    sinal: 'incerto',
    certeza: 'baixa',
    unidade: 'porcento',
  },
  {
    id: 'hs',
    nome: 'HS%',
    valor: 24.3,
    outros: 25.4,
    margemDaDiferenca: [-2.5, 0.3],
    maiorEMelhor: true,
    sinal: 'incerto',
    certeza: 'baixa',
    unidade: 'porcento',
  },
  {
    id: 'fb',
    nome: 'FB por round',
    valor: 11.2,
    outros: 10.1,
    margemDaDiferenca: [-0.2, 2.4],
    maiorEMelhor: true,
    sinal: 'incerto',
    certeza: 'baixa',
    unidade: 'porcento',
  },
  {
    id: 'fd',
    nome: 'FD por round',
    valor: 9.2,
    outros: 10.3,
    margemDaDiferenca: [-2.1, -0.1],
    maiorEMelhor: false,
    sinal: 'forte',
    certeza: 'media',
    unidade: 'porcento',
  },
  {
    id: 'trades',
    nome: 'Trades feitos',
    valor: 19.6,
    outros: 17.2,
    margemDaDiferenca: [0.7, 4.2],
    maiorEMelhor: true,
    sinal: 'forte',
    certeza: 'alta',
    unidade: 'porcento',
  },
];

const mira: Mira = {
  elo: 'Platinum 3',
  armas: [
    {
      arma: 'Vandal',
      valor: 25.7,
      media: 26.9,
      margemDaDiferenca: [-3.0, 0.6],
      kills: 1204,
      sinal: 'incerto',
      certeza: 'baixa',
    },
    {
      arma: 'Phantom',
      valor: 20.1,
      media: 23.8,
      margemDaDiferenca: [-6.0, -1.3],
      kills: 655,
      sinal: 'fraco',
      certeza: 'media',
    },
    {
      arma: 'Guardian',
      valor: 36.4,
      media: 31.7,
      margemDaDiferenca: [-3.9, 13.1],
      kills: 46,
      sinal: 'incerto',
      certeza: 'baixa',
    },
    {
      arma: 'Sheriff',
      valor: 41.9,
      media: 35.2,
      margemDaDiferenca: [1.1, 12.5],
      kills: 148,
      sinal: 'forte',
      certeza: 'media',
    },
  ],
};

const mapas: Mapas = {
  melhor: 'Ascent',
  pior: 'Sunset',
  lista: [
    { mapa: 'Ascent', vitorias: 17, derrotas: 9, empates: 0 },
    { mapa: 'Haven', vitorias: 14, derrotas: 10, empates: 0 },
    { mapa: 'Lotus', vitorias: 12, derrotas: 10, empates: 1 },
    { mapa: 'Split', vitorias: 14, derrotas: 13, empates: 0 },
    { mapa: 'Bind', vitorias: 13, derrotas: 13, empates: 0 },
    { mapa: 'Abyss', vitorias: 4, derrotas: 4, empates: 0 },
    { mapa: 'Pearl', vitorias: 10, derrotas: 12, empates: 0 },
    { mapa: 'Sunset', vitorias: 9, derrotas: 15, empates: 0 },
  ],
};

export const completo: Relatorio = {
  versao: 1,
  amostra: {
    partidas: 180,
    rounds: 3874,
    vitorias: 93,
    de: '2026-10-05T20:12:00-03:00',
    ate: '2026-12-22T23:41:00-03:00',
    eloMenor: 'Platinum 2',
    eloMaior: 'Diamond 1',
  },
  fase: 'completo',
  faltamParaConselhos: 0,
  resumo:
    'Você joga acima da partida: 149 de ADR contra 138 dos outros nove. O que mais te custa round é a primeira partida da sessão, em que quase toda essa vantagem some.',
  consertar: [primeiraDaSessao, agenteYoru, posPlant],
  manter,
  numeros,
  mira,
  mapas,
};

export const semDefeito: Relatorio = {
  ...completo,
  resumo:
    'Testamos as suas 180 partidas e nenhum defeito passou. O que mais te rende round é o dano: 149 de ADR contra 138 dos outros nove.',
  consertar: [],
};

/** Menos partidas, margem mais larga em volta da mesma diferença. */
function maisLarga({ valor, outros, margemDaDiferenca: [menor, maior] }: Numero): Margem {
  const metade = ((maior - menor) / 2) * 1.35;
  return [valor - outros - metade, valor - outros + metade];
}

/** O que dá para ver com 60 partidas, antes dos conselhos. */
export const parcial: Relatorio = {
  ...completo,
  amostra: { ...completo.amostra, partidas: 60, rounds: 1291, vitorias: 32, de: '2026-11-25T19:30:00-03:00' },
  fase: 'numeros',
  faltamParaConselhos: 40,
  resumo:
    'Seu dano está acima da partida: 151 de ADR contra 139 dos outros nove. Ainda é cedo para dizer o que consertar.',
  consertar: [],
  manter: manter
    .slice(0, 1)
    .map(ponto => ({ ...ponto, certeza: 'media' as const, porQueNaoMais: 'São só 60 partidas.' })),
  numeros: numeros.map(n => ({
    ...n,
    margemDaDiferenca: maisLarga(n),
    certeza: n.certeza === 'alta' ? 'media' : 'baixa',
    sinal: n.certeza === 'alta' ? n.sinal : 'incerto',
  })),
  mira: { ...mira, armas: [] },
  mapas: { lista: [], melhor: null, pior: null },
};

export const poucas: Relatorio = {
  ...completo,
  amostra: { ...completo.amostra, partidas: 24, rounds: 507, vitorias: 13, de: '2026-12-08T21:05:00-03:00' },
  fase: 'numeros',
  faltamParaConselhos: 76,
  resumo:
    'Seu ACS está acima da partida: 231 contra 204 dos outros nove. Com 24 partidas, quase todo o resto ainda pode ser acaso.',
  consertar: [],
  manter: [
    {
      ...forte('acs', 'ACS acima da partida', 'Contra 204 dos outros nove.', {
        valor: 231,
        referencia: 204,
        unidade: 'inteiro',
        margemDaDiferenca: [3, 52],
        certeza: 'media',
      }),
      porQueNaoMais: 'São só 24 partidas.',
    },
    {
      ...forte('trades', 'Trade em dia', 'Você trada 22,8% das mortes de aliado perto de você; os outros, 16,9%.', {
        valor: 22.8,
        referencia: 16.9,
        unidade: 'porcento',
        margemDaDiferenca: [0.4, 11.6],
        certeza: 'media',
      }),
      porQueNaoMais: 'São só 24 partidas.',
    },
  ],
  numeros: [
    {
      id: 'adr',
      nome: 'ADR',
      valor: 152,
      outros: 139,
      margemDaDiferenca: [-4, 31],
      maiorEMelhor: true,
      sinal: 'incerto',
      certeza: 'baixa',
      unidade: 'inteiro',
    },
    {
      id: 'acs',
      nome: 'ACS',
      valor: 231,
      outros: 204,
      margemDaDiferenca: [3, 52],
      maiorEMelhor: true,
      sinal: 'forte',
      certeza: 'media',
      unidade: 'inteiro',
    },
    {
      id: 'kd',
      nome: 'K/D',
      valor: 1.09,
      outros: 1.0,
      margemDaDiferenca: [-0.11, 0.3],
      maiorEMelhor: true,
      sinal: 'incerto',
      certeza: 'baixa',
      unidade: 'razao',
    },
    {
      id: 'kast',
      nome: 'KAST',
      valor: 70.6,
      outros: 71.2,
      margemDaDiferenca: [-5.2, 4.1],
      maiorEMelhor: true,
      sinal: 'incerto',
      certeza: 'baixa',
      unidade: 'porcento',
    },
    {
      id: 'hs',
      nome: 'HS%',
      valor: 25.2,
      outros: 25.6,
      margemDaDiferenca: [-3.7, 2.9],
      maiorEMelhor: true,
      sinal: 'incerto',
      certeza: 'baixa',
      unidade: 'porcento',
    },
    {
      id: 'fb',
      nome: 'FB por round',
      valor: 10.7,
      outros: 10.2,
      margemDaDiferenca: [-2.8, 3.8],
      maiorEMelhor: true,
      sinal: 'incerto',
      certeza: 'baixa',
      unidade: 'porcento',
    },
    {
      id: 'fd',
      nome: 'FD por round',
      valor: 11.4,
      outros: 10.1,
      margemDaDiferenca: [-2.2, 4.9],
      maiorEMelhor: false,
      sinal: 'incerto',
      certeza: 'baixa',
      unidade: 'porcento',
    },
    {
      id: 'trades',
      nome: 'Trades feitos',
      valor: 22.8,
      outros: 16.9,
      margemDaDiferenca: [0.4, 11.6],
      maiorEMelhor: true,
      sinal: 'forte',
      certeza: 'media',
      unidade: 'porcento',
    },
  ],
  mira: {
    elo: 'Platinum 3',
    armas: [
      {
        arma: 'Vandal',
        valor: 27.3,
        media: 26.8,
        margemDaDiferenca: [-4.4, 5.6],
        kills: 162,
        sinal: 'incerto',
        certeza: 'baixa',
      },
      {
        arma: 'Phantom',
        valor: 22.6,
        media: 23.9,
        margemDaDiferenca: [-7.8, 5.1],
        kills: 81,
        sinal: 'incerto',
        certeza: 'baixa',
      },
    ],
  },
  mapas: {
    melhor: null,
    pior: null,
    lista: [
      { mapa: 'Haven', vitorias: 5, derrotas: 2, empates: 0 },
      { mapa: 'Ascent', vitorias: 4, derrotas: 3, empates: 0 },
      { mapa: 'Lotus', vitorias: 3, derrotas: 3, empates: 0 },
      { mapa: 'Sunset', vitorias: 1, derrotas: 3, empates: 0 },
    ],
  },
};
