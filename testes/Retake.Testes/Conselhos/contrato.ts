// Contrato entre a análise (082, C#) e as telas (083, React). JSON em camelCase, datas ISO com fuso, números crus:
// quem formata (vírgula, sinal, %) é a tela. Quem escreve frase é a análise. Mudou algo? Pergunte antes: a outra ponta depende disto.

export type Unidade = 'saldo' | 'porcento' | 'porRound' | 'inteiro' | 'razao';
// saldo: rounds a cada 100, já multiplicado (3.2 na tela vira "+3,2"). porcento: 0 a 100. razao: K/D.
export type Certeza = 'alta' | 'media' | 'baixa';
export type Sinal = 'fraco' | 'forte' | 'incerto' | 'igual';
export type Margem = [menor: number, maior: number]; // 95%

export interface Relatorio {
  versao: 1;
  amostra: { partidas: number; rounds: number; vitorias: number; de: string; ate: string; eloMenor: string; eloMaior: string };
  /** numeros: de 20 a 99 partidas, sem conselho. completo: 100 ou mais. */
  fase: 'numeros' | 'completo';
  faltamParaConselhos: number;
  /** Duas frases. */
  resumo: string;
  /** 0 a 3, o que mais custa primeiro. Vazio com fase completo = "nada a consertar". */
  consertar: Ponto[];
  /** 0 a 4. */
  manter: Ponto[];
  numeros: Numero[];
  mira: Mira;
  mapas: Mapas;
}

export interface Ponto {
  /** Estável entre relatórios, serve de endereço: "primeira-da-sessao", "agente-neon". */
  id: string;
  /** Ordem curta, no imperativo: "Aqueça antes da primeira". */
  titulo: string;
  frase: string;
  sinal: Sinal;
  certeza: Certeza;
  /** Por que não é mais certo. Nulo na certeza alta. */
  porQueNaoMais: string | null;
  valor: number;
  referencia: number;
  rotuloReferencia: string; // "nas outras", "mesma função"
  unidade: Unidade;
  margemDaDiferenca: Margem;
  /** Rounds perdidos (ou ganhos, nos fortes) a cada 100 jogados, contando quanto a situação aparece. */
  custo: number;
  grafico: Grafico | null;
  /** Outros números que apontam para o mesmo lado, com a ressalva quando a diferença pode ser acaso. */
  apoio: { frase: string; valor: number; referencia: number; rotuloValor: string; rotuloReferencia: string; unidade: Unidade }[];
  /** "Tentamos derrubar". */
  tentativas: { teste: string; resultado: string; resistiu: boolean }[];
  /** Palpite sobre a causa, sempre dito como palpite. Só em consertar. */
  causa: { palpite: string; ressalva: string } | null;
  treino: { titulo: string; frase: string } | null;
  meta: { titulo: string; frase: string; alvo: number; atual: number; unidade: Unidade; janela: number; rotuloJanela: string } | null;
}

export interface Grafico {
  titulo: string;
  legenda: string;
  unidade: Unidade;
  barras: { rotulo: string; valor: number; margem: Margem; partidas: number; destaque: boolean }[];
}

export interface Numero {
  id: string;
  nome: string; // ADR, ACS, K/D, KAST, HS%, FB por round, FD por round, Trades feitos
  valor: number;
  outros: number;
  margemDaDiferenca: Margem;
  maiorEMelhor: boolean;
  sinal: Sinal;
  certeza: Certeza;
  unidade: Unidade;
}

/** HS% só de Vandal, Phantom, Guardian e Sheriff. Sem conselho aqui: quando há, ele vira um Ponto em consertar. */
export interface Mira {
  elo: string; // contra quem se compara: "Ascendant 3"
  armas: { arma: string; valor: number; media: number; margemDaDiferenca: Margem; tiros: number; sinal: Sinal; certeza: Certeza }[];
}

/** Só para ler, sem conselho. Do melhor para o pior. */
export interface Mapas {
  lista: { mapa: string; vitorias: number; derrotas: number; empates: number }[];
  /** Nulos se nenhum mapa tem partidas bastantes ou se todos empatam. */
  melhor: string | null;
  pior: string | null;
}

/** Acompanhamento de uma meta assumida. Quem calcula é a tarefa da API (084); a tela já pode ser feita com exemplo. */
export interface Evolucao {
  pontoId: string;
  titulo: string;
  frase: string;
  unidade: Unidade;
  alvo: number;
  janela: number;
  media: number | null;
  margem: Margem | null;
  mediaAntes: number;
  antes: { data: string; valor: number }[];
  depois: { data: string; valor: number }[];
  situacao: 'poucas' | 'bateu' | 'naoBateu';
}
