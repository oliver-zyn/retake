// Tudo aqui é inventado: não vem de nenhum jogador nem de nenhuma partida.
import type {
  Corte,
  Explicacao,
  Lugar,
  Margem,
  Mapas,
  MelhorArma,
  Mira,
  Numero,
  PartidaDaSessao,
  Ponto,
  Relatorio,
  Sinal,
} from '../contrato';

const SALDO = 'Rounds a mais ou a menos que os outros nove da partida, a cada 10 partidas de cada tipo.';

export const primeiraDaSessao: Ponto = {
  id: 'primeira-da-sessao',
  titulo: 'Aqueça antes da primeira',
  frase:
    'Na primeira partida da sessão você rende menos que nas outras: cerca de 3 rounds a menos a cada 10 primeiras partidas.',
  curta: 'A cada 10 primeiras partidas, 3 rounds a menos que nas outras.',
  agente: null,
  sinal: 'fraco',
  certeza: 'alta',
  porQueNaoMais: null,
  valor: 0.4,
  referencia: 3.0,
  rotuloValor: 'na primeira',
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
      { rotulo: '1ª', valor: 0.4, margem: [-1.2, 1.9], partidas: 58, destaque: true, taxas: null },
      { rotulo: '2ª', valor: 3.6, margem: [1.8, 5.3], partidas: 47, destaque: false, taxas: null },
      { rotulo: '3ª', valor: 3.3, margem: [1.2, 5.5], partidas: 33, destaque: false, taxas: null },
      { rotulo: '4ª ou mais', valor: 2.1, margem: [0.2, 4.1], partidas: 42, destaque: false, taxas: null },
    ],
  },
  apoio: [
    {
      frase: 'Kills por partida acima da média dos outros nove.',
      valor: 0.3,
      referencia: 1.2,
      rotuloValor: 'na primeira',
      rotuloReferencia: 'nas outras',
      unidade: 'porPartida',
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
  termos: ['sessao', 'saldo'],
  causa: {
    palpite: 'falta de aquecimento.',
    ressalva:
      'Os dados mostram que a primeira é pior, não por que ela é pior. Se você já aquece e o saldo não sobe, a causa é outra.',
  },
  treino: {
    titulo: '15 minutos antes da ranked',
    frase: 'Antes da primeira ranked de cada sessão, faça 5 minutos de bots no range e 10 minutos de DM.',
    curta: '5 minutos de bots no range e 10 minutos de DM.',
  },
};

export const agenteYoru: Ponto = {
  id: 'agente-yoru',
  titulo: 'Deixe o Yoru fora da ranked',
  frase:
    'Em 16 partidas com Yoru, você rendeu menos que com os seus outros agentes: cerca de 6 rounds a menos a cada 10 dessas partidas.',
  curta: 'A cada 10 partidas de Yoru, 6 rounds a menos.',
  agente: 'Yoru',
  sinal: 'fraco',
  certeza: 'media',
  porQueNaoMais:
    'São 16 partidas, e o Yoru foi escolhido entre 7 agentes: o pior de 7 sempre parece ruim. Por enquanto, prefira os outros.',
  valor: -3.1,
  referencia: 2.6,
  rotuloValor: 'com o Yoru',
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
      { rotulo: 'Killjoy', valor: 4.2, margem: [1.4, 7.1], partidas: 34, destaque: false, taxas: null },
      { rotulo: 'Sova', valor: 3.5, margem: [0.9, 6.2], partidas: 38, destaque: false, taxas: null },
      { rotulo: 'Viper', valor: 2.7, margem: [-0.6, 5.9], partidas: 25, destaque: false, taxas: null },
      { rotulo: 'Raze', valor: 2.2, margem: [-0.8, 5.1], partidas: 29, destaque: false, taxas: null },
      { rotulo: 'Skye', valor: 1.6, margem: [-2.2, 5.5], partidas: 21, destaque: false, taxas: null },
      { rotulo: 'Breach', valor: 0.3, margem: [-4.1, 4.6], partidas: 17, destaque: false, taxas: null },
      { rotulo: 'Yoru', valor: -3.1, margem: [-7.0, 0.8], partidas: 16, destaque: true, taxas: null },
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
  termos: ['saldo'],
  causa: {
    palpite: 'entrar sozinho depois do teleporte.',
    ressalva: 'O FD sobe junto, mas os dados não dizem como você morreu.',
  },
  treino: {
    titulo: '20 minutos no custom',
    frase: 'Combine com alguém do time a volta do teleporte, um site por dia, e só depois volte para a ranked.',
    curta: 'Combine a volta do teleporte, um site por dia.',
  },
};

export const dueloDePerto: Ponto = {
  id: 'duelo-perto',
  titulo: 'De perto, entre com a mira já no canto',
  frase: 'Você ganha 44,6% dos duelos de perto, até 10 m. Os outros da partida, 50,2%.',
  curta: 'Você ganha 45%. Os outros, 50%.',
  agente: null,
  sinal: 'fraco',
  certeza: 'alta',
  porQueNaoMais: null,
  valor: 44.6,
  referencia: 50.2,
  rotuloValor: 'você',
  rotuloReferencia: 'os outros nove',
  unidade: 'porcento',
  margemDaDiferenca: [-9.1, -2.3],
  custo: 1.4,
  efeito: 'Custa cerca de 1 round a cada 10 partidas.',
  grafico: {
    titulo: 'Duelos ganhos por distância',
    legenda: 'De cada 100 duelos, quantos você ganha e quantos os outros nove da partida ganham.',
    unidade: 'porcento',
    barras: [
      {
        rotulo: 'Perto',
        valor: -5.6,
        margem: [-9.1, -2.3],
        partidas: 180,
        destaque: true,
        taxas: { voce: 44.6, outros: 50.2 },
      },
      {
        rotulo: 'Médio',
        valor: 3.4,
        margem: [0.9, 5.8],
        partidas: 180,
        destaque: false,
        taxas: { voce: 53.1, outros: 49.7 },
      },
      {
        rotulo: 'Longe',
        valor: 0.4,
        margem: [-3.7, 4.6],
        partidas: 174,
        destaque: false,
        taxas: { voce: 50.8, outros: 50.4 },
      },
    ],
  },
  apoio: [],
  tentativas: [
    { teste: 'Só a metade antiga das partidas', resultado: '−4,8 pontos', resistiu: true },
    { teste: 'Só a metade nova', resultado: '−6,3 pontos', resistiu: true },
  ],
  termos: [],
  causa: {
    palpite: 'você entra correndo ou abre dois ângulos de uma vez, e o inimigo atira primeiro.',
    ressalva: 'As partidas mostram o que acontece, não o motivo.',
  },
  treino: {
    titulo: '15 minutos de entrada de canto',
    frase: 'Entre em cada site com a mira já no canto, um ângulo por vez. Depois, 5 minutos de DM só de perto.',
    curta: 'Entre nos sites com a mira já no canto. Depois, DM só de perto.',
  },
};

const posPlant: Ponto = {
  id: 'pos-plant',
  titulo: 'Pós-plant: fique de olho',
  frase: 'Depois do plant, você ganha 61,5% dos rounds; quem joga na mesma função, 64,2%.',
  curta: 'Você ganha 62%. Os outros, 64%.',
  agente: null,
  sinal: 'incerto',
  certeza: 'baixa',
  porQueNaoMais: 'A diferença some quando se olha só a metade nova das partidas. Pode ser acaso.',
  valor: 61.5,
  referencia: 64.2,
  rotuloValor: 'você',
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
  termos: ['saldo'],
  causa: null,
  treino: null,
};

export const manter: Ponto[] = [
  forte('dano', 'Dano acima da partida', 'Você causa 149 de dano por round. Os outros da partida, 138.', {
    curta: '149 por round. Os outros, 138.',
    valor: 149,
    referencia: 138,
    unidade: 'inteiro',
    margemDaDiferenca: [5, 17],
    certeza: 'alta',
  }),
  forte('joga-junto', 'Joga junto', 'Você trada 19,6% das mortes de aliado perto de você; os outros, 17,2%.', {
    curta: 'Trade em 20% das vezes. Os outros, 17%.',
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
      curta: 'Você ganha 37%. Os outros, 31%.',
      valor: 37.2,
      referencia: 31.1,
      unidade: 'porcento',
      margemDaDiferenca: [1.6, 10.4],
      certeza: 'alta',
    },
  ),
  forte(
    'agente-killjoy',
    'Escolha Killjoy sempre que der',
    'Em 34 partidas com Killjoy, você rendeu mais que com os seus outros agentes: cerca de 3 rounds a mais a cada 10 dessas partidas.',
    {
      curta: 'A cada 10 partidas, 3 rounds a mais.',
      agente: 'Killjoy',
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
  medida: Pick<Ponto, 'curta' | 'valor' | 'referencia' | 'unidade' | 'margemDaDiferenca' | 'certeza'> & {
    agente?: string;
  },
): Ponto {
  return {
    id,
    titulo,
    frase,
    agente: null,
    sinal: 'forte',
    porQueNaoMais:
      medida.certeza === 'alta' ? null : 'Foi o melhor entre 7 agentes, e o melhor de 7 sempre parece bom.',
    rotuloValor: 'você',
    rotuloReferencia: medida.unidade === 'saldo' ? 'com os outros agentes' : 'os outros nove',
    custo: 0.6,
    efeito: 'Rende cerca de 1 round a cada 10 partidas.',
    grafico: null,
    apoio: [],
    tentativas: [
      { teste: 'Só a metade antiga das partidas', resultado: 'a vantagem continua', resistiu: true },
      { teste: 'Só a metade nova', resultado: 'a vantagem continua', resistiu: true },
    ],
    termos: medida.unidade === 'saldo' ? ['saldo'] : [],
    causa: null,
    treino: null,
    ...medida,
  };
}

/** As mesmas palavras do servidor: com a margem fora do zero, o lado é sempre dito. */
function veredito(sinal: Sinal, [menor, maior]: Margem, maiorEMelhor = true): string {
  if (sinal === 'igual') return 'Na média';
  if (sinal === 'forte') return maiorEMelhor ? 'Acima da média' : 'Melhor que a média';
  if (sinal === 'fraco') return maiorEMelhor ? 'Abaixo da média' : 'Pior que a média';
  if (menor <= 0 && maior >= 0) return 'Ainda não dá para dizer';
  if (maiorEMelhor) return menor > 0 ? 'Acima, sem certeza' : 'Abaixo, sem certeza';
  return menor > 0 ? 'Pior, sem certeza' : 'Melhor, sem certeza';
}

function detalhe(sinal: Sinal, [menor, maior]: Margem): string {
  const [de, ate] = [menor, maior].map(v =>
    v.toLocaleString('pt-BR', { maximumFractionDigits: 2, signDisplay: 'exceptZero' }),
  );
  const faixa = `A diferença para a média fica entre ${de} e ${ate}`;
  if (sinal === 'igual') return `${faixa}: pode não haver diferença nenhuma.`;
  if (sinal !== 'incerto') return `${faixa}.`;
  return menor <= 0 && maior >= 0
    ? `${faixa}: ainda pode ser para um lado ou para o outro.`
    : `${faixa}. Parece real, mas não passou em todos os testes.`;
}

const SIGNIFICADO: Record<string, string> = {
  adr: 'Dano que você causa por round.',
  acs: 'Pontos de combate do placar, por round.',
  kd: 'Kills para cada morte sua.',
  kast: 'Rounds em que você ajudou de algum jeito.',
  hs: 'Tiros certeiros que pegam na cabeça.',
  fb: 'A primeira kill do round é sua.',
  fd: 'A primeira morte do round é a sua. Menos é melhor.',
  trades: 'Você mata quem acabou de matar um aliado perto.',
};

function numero(
  id: string,
  nome: string,
  valor: number,
  outros: number,
  margemDaDiferenca: Margem,
  sinal: Sinal,
  unidade: Numero['unidade'],
): Numero {
  const maiorEMelhor = id !== 'fd';
  return {
    id,
    nome,
    significado: SIGNIFICADO[id] ?? '',
    valor,
    outros,
    margemDaDiferenca,
    maiorEMelhor,
    sinal,
    veredito: veredito(sinal, margemDaDiferenca, maiorEMelhor),
    detalhe: detalhe(sinal, margemDaDiferenca),
    unidade,
    sempre: null,
  };
}

const mira = (
  arma: string,
  valor: number,
  media: number,
  margemDaDiferenca: Margem,
  kills: number,
  sinal: Sinal,
): Mira['armas'][number] => ({
  arma,
  valor,
  media,
  margemDaDiferenca,
  kills,
  sinal,
  veredito: veredito(sinal, margemDaDiferenca),
  detalhe: detalhe(sinal, margemDaDiferenca),
});

/** A regra do servidor para uma margem que passa pelo zero, na unidade da tela. */
function cabeNaMedia(id: string, [menor, maior]: Margem, outros: number): boolean {
  const pontaMaisLonge = Math.max(-menor, maior);
  if (id === 'kast') return pontaMaisLonge <= 4;
  if (id === 'adr' || id === 'acs') return pontaMaisLonge <= 0.1 * outros;
  return (maior - menor) / 2 <= 0.15 * outros;
}

const numeros: Numero[] = [
  numero('adr', 'ADR', 149, 138, [5, 17], 'forte', 'inteiro'),
  numero('acs', 'ACS', 226, 203, [12, 34], 'forte', 'inteiro'),
  numero('kd', 'K/D', 1.07, 0.99, [0.01, 0.15], 'forte', 'razao'),
  numero('kast', 'KAST', 72.4, 71.4, [0.1, 1.9], 'incerto', 'porcento'),
  numero('hs', 'HS%', 24.3, 24.6, [-1.7, 1.1], 'igual', 'porcento'),
  numero('fb', 'FB por partida', 2.41, 2.17, [-0.04, 0.52], 'incerto', 'porPartida'),
  numero('fd', 'FD por partida', 1.98, 2.3, [-0.52, -0.13], 'forte', 'porPartida'),
  numero('trades', 'Trades feitos', 19.6, 17.2, [0.7, 4.2], 'forte', 'porcento'),
];

const COMO_CONTAMOS_O_HS =
  'HS% de cada arma, como no Tracker: dos tiros que acertaram quem você matou com ela, quantos foram na cabeça. Média de comparação: Platinum 3.';

const miraDele: Mira = {
  comoContamos: COMO_CONTAMOS_O_HS,
  armas: [
    mira('Vandal', 25.7, 26.9, [-3.0, 0.6], 1204, 'igual'),
    mira('Phantom', 20.1, 23.8, [-6.0, -1.3], 655, 'fraco'),
    mira('Guardian', 36.4, 31.7, [-3.9, 13.1], 46, 'incerto'),
    mira('Sheriff', 41.9, 35.2, [1.1, 12.5], 148, 'forte'),
  ],
  faltam: null,
};

const mapas: Mapas = {
  melhor: 'Ascent',
  pior: 'Sunset',
  faltam: null,
  lista: [
    { mapa: 'Ascent', vitorias: 17, derrotas: 9, empates: 0 },
    { mapa: 'Haven', vitorias: 14, derrotas: 10, empates: 0 },
    { mapa: 'Lotus', vitorias: 12, derrotas: 10, empates: 2 },
    { mapa: 'Split', vitorias: 14, derrotas: 13, empates: 0 },
    { mapa: 'Bind', vitorias: 13, derrotas: 13, empates: 0 },
    { mapa: 'Abyss', vitorias: 4, derrotas: 3, empates: 0 },
    { mapa: 'Pearl', vitorias: 10, derrotas: 12, empates: 0 },
    { mapa: 'Sunset', vitorias: 9, derrotas: 15, empates: 0 },
  ],
};

const melhorArma: MelhorArma = {
  titulo: 'Jogue de Vandal',
  frase: 'Contra arma forte, você ganha 52% dos duelos com a Vandal e 45% com a Phantom.',
  recomendada: 'Vandal',
  armas: [
    { arma: 'Vandal', duelos: 1846, taxa: 51.8, outros: 48.3 },
    { arma: 'Phantom', duelos: 902, taxa: 45.1, outros: 47.2 },
    { arma: 'Operator', duelos: 171, taxa: 53.8, outros: 50.4 },
    { arma: 'Sheriff', duelos: 128, taxa: 28.9, outros: 27.5 },
    { arma: 'Guardian', duelos: 58, taxa: null, outros: null },
  ],
  conta: 'A Vandal menos a Phantom fica entre +2,4 e +10,9 pontos. O zero fica de fora, e por isso dá para escolher.',
  distancia: {
    frase: 'Você ganha mais duelos de longe: 55% a mais de 25 m, contra 47% de perto, até 10 m.',
    curta: 'De rifle, você ganha mais de longe: 55%, contra 47% de perto.',
    conta:
      'Na distância só entram duelos em que os dois estavam de Vandal ou Phantom: 443 de perto e 630 de longe. De perto menos de longe fica entre −14,1 e −1,9 pontos.',
  },
  comoContamos:
    'Duelo aqui é kill com a arma ou morte com ela na mão, contra quem estava de arma forte, como Vandal, Phantom ou Operator. A arma na mão é a que você comprou; o round em que você matou com outra não entra.',
};

const poucosDuelos: MelhorArma = {
  ...melhorArma,
  titulo: 'Ainda não dá para dizer',
  frase:
    'Com menos de 100 duelos, a sorte pesa mais que a arma. Contra arma forte, você tem 212 com a Vandal e 64 com a Phantom.',
  recomendada: null,
  armas: [
    { arma: 'Vandal', duelos: 212, taxa: 49.1, outros: 48.0 },
    { arma: 'Phantom', duelos: 64, taxa: null, outros: null },
  ],
  conta: null,
  distancia: null,
};

const explicacoes: Explicacao[] = [
  {
    id: 'adr',
    nome: 'ADR',
    oQueE: 'ADR é o dano que você causa por round, em média.',
    exemplo: 'Com 149, em cada round você tira 149 de vida: um inimigo com o colete cheio.',
  },
  {
    id: 'acs',
    nome: 'ACS',
    oQueE:
      'ACS é a média, por round, dos pontos de combate do placar. O jogo dá pontos por dano, por kill e por ajudar o time, e a kill feita cedo no round vale mais.',
    exemplo: 'Seu ACS é 226. O dos outros nove das suas partidas é 203.',
  },
  {
    id: 'kd',
    nome: 'K/D',
    oQueE: 'K/D é quantas kills você faz para cada morte sua. Em 1,00, as duas empatam.',
    exemplo: 'Com 1,07, a cada 100 mortes você faz 107 kills.',
  },
  {
    id: 'kast',
    nome: 'KAST',
    oQueE:
      'KAST é a parte dos rounds em que você fez pelo menos uma destas coisas: kill, assistência, sobreviver ou morrer e ter trade.',
    exemplo: 'Com 72,4%, você conseguiu alguma delas em cerca de 16 dos 22 rounds de uma partida sua.',
  },
  {
    id: 'hs',
    nome: 'HS%',
    oQueE:
      'HS% é a parte dos tiros certeiros que pega na cabeça. Tiro que erra não conta. O HS% geral soma todas as armas; o de uma arma só, como no Tracker, conta os tiros em quem você matou com ela.',
    exemplo: 'Com 24,3%, de cada 10 tiros que você acerta, cerca de 2 são na cabeça.',
  },
  {
    id: 'fb',
    nome: 'FB por partida',
    oQueE: 'FB, de first blood, é a primeira kill do round. Quem faz deixa o time com um a mais.',
    exemplo: 'Com 2,4 por partida, a primeira kill é sua em cerca de 1 a cada 9 rounds.',
  },
  {
    id: 'fd',
    nome: 'FD por partida',
    oQueE:
      'FD, de first death, é a primeira morte do round. Quem toma deixa o time com um a menos. Aqui, quanto menos, melhor.',
    exemplo: 'Com 2,0 por partida, o primeiro a morrer é você em cerca de 1 a cada 11 rounds.',
  },
  {
    id: 'trades',
    nome: 'Trades feitos',
    oQueE:
      'Trade é matar, em até 5 segundos, quem acabou de matar um aliado. Contam as mortes de aliado a até 20 metros de você.',
    exemplo: 'Com 19,6%, de cada 10 dessas mortes você faz o trade em cerca de 2.',
  },
  {
    id: 'saldo',
    nome: 'Saldo',
    oQueE:
      'Cada kill sua aumenta a chance de o time vencer o round, e a sua morte diminui. O saldo soma essas mudanças e compara com os outros nove. Ele sai em rounds para dar o tamanho, mas é conta de chance: não são rounds que apareceram no placar.',
    exemplo:
      'Somando tudo o que você jogou, você rende cerca de 2 rounds a mais que os outros nove a cada 10 partidas.',
  },
  {
    id: 'certeza',
    nome: 'Certeza',
    oQueE:
      'Antes de dizer algo, testamos se não é sorte, se não é o agente e se repete na metade antiga e na nova das suas partidas. Certeza alta passou em todos os testes. Média não fechou algum. Baixa ainda pode ser sorte: é só para ficar de olho.',
    exemplo: '“Aqueça antes da primeira” passou em 6 de 6 testes: certeza alta.',
  },
  {
    id: 'sessao',
    nome: 'Sessão',
    oQueE:
      'Sessão é uma sequência de partidas sem parar por 1 hora ou mais. O site só busca ranked: DM ou unrated antes não contam.',
    exemplo: 'Das suas 180 ranked, 58 abriram uma sessão.',
  },
];

type Mudanca = 'forte' | 'fraco' | 'igual';

const MUDOU: Record<Mudanca, string> = { forte: 'Melhorou', fraco: 'Piorou', igual: 'Igual ao de sempre' };

/** Um número nas últimas partidas, com o de todas ao lado. */
function recente(
  id: string,
  nas: { valor: number; outros: number; margem: Margem; sinal: Sinal },
  mudou: Mudanca = 'igual',
): Numero {
  const n = numeros.find(todas => todas.id === id) as Numero;
  const diferenca = nas.valor - n.valor;
  const folga = mudou === 'igual' ? Math.abs(diferenca) + n.valor * 0.05 : Math.abs(diferenca) * 0.6;
  const faixa = [diferenca - folga, diferenca + folga].map(v =>
    v.toLocaleString('pt-BR', { maximumFractionDigits: 2 }),
  );
  return {
    ...numero(id, n.nome, nas.valor, nas.outros, nas.margem, nas.sinal, n.unidade),
    sempre: {
      valor: n.valor,
      sinal: mudou,
      veredito: MUDOU[mudou],
      detalhe: `A diferença para o de sempre fica entre ${faixa.join(' e ')}${mudou === 'igual' ? ': pode ser só oscilação.' : '.'}`,
    },
  };
}

const NAS_ULTIMAS_20: Numero[] = [
  recente('adr', { valor: 168, outros: 139, margem: [11, 47], sinal: 'forte' }, 'forte'),
  recente('acs', { valor: 251, outros: 204, margem: [18, 76], sinal: 'forte' }, 'forte'),
  recente('kd', { valor: 1.16, outros: 0.98, margem: [-0.03, 0.39], sinal: 'incerto' }),
  recente('kast', { valor: 71.1, outros: 71.6, margem: [-5.9, 4.8], sinal: 'incerto' }),
  recente('hs', { valor: 18.2, outros: 24.9, margem: [-10.4, -3.1], sinal: 'fraco' }, 'fraco'),
  recente('fb', { valor: 2.6, outros: 2.15, margem: [-0.34, 1.29], sinal: 'incerto' }),
  recente('fd', { valor: 2.11, outros: 2.28, margem: [-0.88, 0.58], sinal: 'incerto' }),
  recente('trades', { valor: 21.4, outros: 17.1, margem: [-2.6, 11.5], sinal: 'incerto' }),
];

/** Um corte inventado. Os maiores ficam mais perto dos números de sempre, e nenhum deles muda. */
function corte(partidas: number, de: string, mudancas: Partial<Corte> = {}): Corte {
  const dele = numeros.map(n =>
    recente(n.id, { valor: n.valor, outros: n.outros, margem: n.margemDaDiferenca, sinal: n.sinal }),
  );
  return {
    partidas,
    amostra: { ...completo.amostra, partidas, rounds: partidas * 21, vitorias: Math.round(partidas * 0.55), de },
    resumo: 'Tudo igual ao de sempre: as diferenças que aparecem podem ser só oscilação.',
    numeros: dele,
    numerosQueFaltam: null,
    melhorArma,
    mira: miraDele,
    mapas,
    explicacoes: explicacoes.slice(0, numeros.length),
    ...mudancas,
  };
}

const ultimas20 = (): Corte =>
  corte(20, '2026-12-11T20:40:00-03:00', {
    resumo: 'Melhorou: ADR e ACS. Piorou: HS%. O resto está igual ao de sempre.',
    numeros: NAS_ULTIMAS_20,
    explicacoes: explicacoes.slice(0, numeros.length).map(e =>
      e.id === 'adr'
        ? {
            ...e,
            exemplo: 'Com 168, em cada round você tira 168 de vida: pouco mais que um inimigo com o colete cheio.',
          }
        : e,
    ),
    melhorArma: poucosDuelos,
    mira: {
      comoContamos: COMO_CONTAMOS_O_HS,
      armas: [
        mira('Vandal', 19.4, 27.2, [-13.1, -2.6], 171, 'fraco'),
        mira('Phantom', 18.8, 23.5, [-11.9, 2.7], 52, 'incerto'),
      ],
      faltam: 'Sem HS% de Guardian e Sheriff: faltam partidas. São precisas 10 com kill de cada arma.',
    },
    mapas: {
      melhor: null,
      pior: null,
      faltam: 'Para dizer o melhor e o pior mapa, faltam partidas: são precisas 10 em pelo menos dois mapas.',
      lista: [
        { mapa: 'Haven', vitorias: 4, derrotas: 1, empates: 0 },
        { mapa: 'Ascent', vitorias: 4, derrotas: 3, empates: 0 },
        { mapa: 'Split', vitorias: 2, derrotas: 2, empates: 0 },
        { mapa: 'Sunset', vitorias: 1, derrotas: 3, empates: 0 },
      ],
    },
  });

/** Tantos pontos em volta de um lugar, espalhados sempre do mesmo jeito. */
const pontos = (quantos: number, x: number, y: number, raio: number) =>
  Array.from({ length: quantos }, (_, i) => {
    const [longe, giro] = [raio * Math.sqrt((i + 0.5) / quantos), i * 2.4];
    return `M${(x + longe * Math.cos(giro)).toFixed(1)} ${(y + longe * Math.sin(giro)).toFixed(1)}h0`;
  }).join('');

const mainDaAbyss: Lugar = {
  id: 'abyss-ataque-a-main',
  titulo: 'A Main, no ataque da Abyss',
  chamada: 'Abyss, ataque: cuidado no A Main',
  frase:
    'No ataque da Abyss, você é o first death no A Main três vezes mais que os outros: 27% das vezes em que o round abre com você ali, contra 9%.',
  curta: 'Você é o FD em 14 de 52 rounds ali. O normal: 5.',
  certeza: 'media',
  porQueNaoMais: 'Não é mais certo porque procuramos em 160 lugares, e uma diferença assim ainda pode sair por sorte.',
  rever: 'Reveja os rounds em que você abre por ali. Palpite: você entra antes da flash ou da smoke.',
  desenho: {
    descricao: 'A Abyss vista de cima, com as suas 14 first deaths no A Main marcadas.',
    legenda: 'Em destaque, as suas 14 first deaths no A Main. Os pontos menores são as suas outras mortes no ataque.',
    largura: 94,
    altura: 108,
    // Um mapa inventado: só precisa ter corredor, sala e buraco.
    chao: 'M30 4h28v12h14v10h16v22h-10v14h8v20h-22v18h-34v-12h-14v-20h-10v-26h12v-14h12zM40 26v16h12v-16zM36 58v14h20v-14z',
    mortes: pontos(14, 74, 34, 6),
    lugar: { nome: 'A Main', x: 74, y: 34 },
    outras: pontos(40, 47, 18, 7) + pontos(50, 27, 48, 8) + pontos(50, 46, 88, 9) + pontos(30, 70, 66, 7),
    sites: [
      { nome: 'A', x: 35, y: 11 },
      { nome: 'B', x: 35, y: 92 },
    ],
  },
};

const pocketDaCorrode: Lugar = {
  id: 'corrode-defesa-a-pocket',
  titulo: 'A Pocket, na defesa da Corrode',
  chamada: 'Corrode, defesa: cuidado no A Pocket',
  frase:
    'Na defesa da Corrode, você morre no A Pocket duas vezes mais que os outros: a cada 100 kills com você ali, em 24 quem morre é você. Com os outros ali, em 11.',
  curta: 'Você morre 37 vezes ali. O normal: 17.',
  certeza: 'alta',
  porQueNaoMais: null,
  rever:
    'Reveja as suas mortes ali. Palpite: você continua no lugar depois de ser visto, em vez de recuar ou trocar de ângulo.',
  desenho: {
    descricao: 'A Corrode vista de cima, com as suas 37 mortes no A Pocket marcadas.',
    legenda: 'Em destaque, as suas 37 mortes no A Pocket. Os pontos menores são as suas outras mortes na defesa.',
    largura: 104,
    altura: 86,
    chao: 'M8 20h20v-14h30v10h18v-8h20v30h-8v18h8v22h-28v-8h-22v12h-30v-20h-8zM34 24v18h16v-18zM62 36v16h14v-16z',
    mortes: pontos(37, 84, 24, 7),
    lugar: { nome: 'A Pocket', x: 84, y: 24 },
    outras: pontos(60, 40, 13, 6) + pontos(50, 22, 56, 9) + pontos(40, 80, 64, 8),
    sites: [
      { nome: 'A', x: 66, y: 24 },
      { nome: 'B', x: 34, y: 64 },
    ],
  },
};

/** Uma partida com os rounds em ordem: G é ganho, p é perdido. A troca de lado vem no 13º e, dali em diante, a cada round. */
export function partida(
  mapa: string,
  agente: string | null,
  comeco: 'ataque' | 'defesa',
  rounds: string,
  resultado?: PartidaDaSessao['resultado'],
): PartidaDaSessao {
  const outro = comeco === 'ataque' ? 'defesa' : 'ataque';
  const ganhos = [...rounds].filter(r => r === 'G').length;
  const perdidos = rounds.length - ganhos;
  return {
    mapa,
    agente,
    resultado: resultado ?? (ganhos > perdidos ? 'vitoria' : ganhos < perdidos ? 'derrota' : 'empate'),
    ganhos,
    perdidos,
    rounds: [...rounds].map((r, i) => ({
      ganhou: r === 'G',
      lado: i < 12 ? comeco : i < 24 ? outro : i % 2 === 0 ? comeco : outro,
    })),
  };
}

const NOTA_DO_FILTRO =
  'O filtro de partidas vale para os números, as armas e os mapas. Os conselhos usam sempre todas as suas partidas.';

export const completo: Relatorio = {
  versao: 8,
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
  ultimaSessao: {
    em: '2026-12-22T21:32:00-03:00',
    partidas: [
      partida('Sunset', 'Yoru', 'ataque', 'ppGpppGpppGppGGpGpp'),
      partida('Ascent', 'Killjoy', 'defesa', 'GGpGGGppGGpGpGGppGpGG'),
      // Um agente que a pasta da arte ainda não tem
      partida('Haven', 'Veto', 'ataque', 'GpGGppGGpGpGpGGpGppGpGG'),
    ],
  },
  consertar: [primeiraDaSessao, agenteYoru, posPlant],
  manter,
  lugares: [mainDaAbyss, pocketDaCorrode],
  numeros,
  melhorArma,
  mira: miraDele,
  mapas,
  explicacoes,
  // Preenchido abaixo: os cortes partem deste mesmo relatório.
  filtro: { nota: NOTA_DO_FILTRO, cortes: [] },
};

completo.filtro.cortes = [corte(100, '2026-11-08T19:55:00-03:00'), corte(50, '2026-11-29T21:10:00-03:00'), ultimas20()];

export const semDefeito: Relatorio = {
  ...completo,
  resumo:
    'Testamos as suas 180 partidas e nenhum defeito passou. O que mais te rende round é o dano: 149 de ADR contra 138 dos outros nove.',
  consertar: [],
  lugares: [],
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
  lugares: [],
  manter: manter
    .slice(0, 1)
    .map(ponto => ({ ...ponto, certeza: 'media' as const, porQueNaoMais: 'São só 60 partidas.' })),
  numeros: numeros.map(n => {
    const margem = maisLarga(n);
    const passaPeloZero = margem[0] <= 0 && margem[1] >= 0;
    const sinal = !passaPeloZero ? n.sinal : cabeNaMedia(n.id, margem, n.outros) ? 'igual' : 'incerto';
    return numero(n.id, n.nome, n.valor, n.outros, margem, sinal, n.unidade);
  }),
  melhorArma: poucosDuelos,
  mira: { ...miraDele, armas: [] },
  mapas: { lista: [], melhor: null, pior: null, faltam: null },
  filtro: {
    nota: NOTA_DO_FILTRO.replace('Os conselhos', 'Os pontos fortes'),
    cortes: completo.filtro.cortes.filter(c => c.partidas < 60),
  },
};

export const poucas: Relatorio = {
  ...completo,
  amostra: { ...completo.amostra, partidas: 24, rounds: 507, vitorias: 13, de: '2026-12-08T21:05:00-03:00' },
  fase: 'numeros',
  faltamParaConselhos: 76,
  resumo:
    'Seu ACS está acima da partida: 231 contra 204 dos outros nove. Com 24 partidas, quase todo o resto ainda pode ser acaso.',
  consertar: [],
  lugares: [],
  manter: [
    {
      ...forte('acs', 'ACS acima da partida', 'Você faz 231 de ACS. Os outros da partida, 204.', {
        curta: '231 por round. Os outros, 204.',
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
        curta: 'Trade em 23% das vezes. Os outros, 17%.',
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
    numero('adr', 'ADR', 152, 139, [-1, 27], 'incerto', 'inteiro'),
    numero('acs', 'ACS', 231, 204, [3, 52], 'forte', 'inteiro'),
    numero('kd', 'K/D', 1.09, 1.0, [-0.11, 0.3], 'incerto', 'razao'),
    numero('kast', 'KAST', 70.6, 71.2, [-5.2, 4.1], 'incerto', 'porcento'),
    numero('hs', 'HS%', 25.2, 25.6, [-3.7, 2.9], 'igual', 'porcento'),
    numero('fb', 'FB por partida', 2.26, 2.15, [-0.59, 0.8], 'incerto', 'porPartida'),
    numero('fd', 'FD por partida', 2.41, 2.13, [-0.46, 1.03], 'incerto', 'porPartida'),
    numero('trades', 'Trades feitos', 22.8, 16.9, [0.4, 11.6], 'forte', 'porcento'),
  ],
  melhorArma: poucosDuelos,
  mira: {
    comoContamos: COMO_CONTAMOS_O_HS,
    armas: [
      mira('Vandal', 27.3, 26.8, [-4.4, 5.6], 162, 'incerto'),
      mira('Phantom', 22.6, 23.9, [-7.8, 5.1], 81, 'incerto'),
    ],
    faltam: null,
  },
  mapas: {
    melhor: null,
    pior: null,
    faltam: null,
    lista: [
      { mapa: 'Haven', vitorias: 5, derrotas: 2, empates: 0 },
      { mapa: 'Ascent', vitorias: 4, derrotas: 3, empates: 0 },
      { mapa: 'Lotus', vitorias: 3, derrotas: 3, empates: 0 },
      { mapa: 'Sunset', vitorias: 1, derrotas: 3, empates: 0 },
    ],
  },
  filtro: { ...parcial.filtro, cortes: parcial.filtro.cortes.filter(c => c.partidas < 24) },
};
