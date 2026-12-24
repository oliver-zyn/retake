// Contrato entre o servidor (C#) e as telas (React). JSON em camelCase, datas ISO com fuso, números crus: quem formata
// (vírgula, sinal, %) é a tela. Quem escreve frase é o servidor. Os testes do servidor leem este arquivo e acusam diferença.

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

/** Acompanhamento de uma meta assumida. */
export interface Evolucao {
  pontoId: string;
  titulo: string;
  frase: string;
  /** O que se mede: "HS% de Vandal". */
  tituloGrafico: string;
  unidade: Unidade;
  alvo: number;
  janela: number;
  /** O que cada medida é: "primeiras partidas da sessão". */
  rotuloJanela: string;
  media: number | null;
  margem: Margem | null;
  mediaAntes: number;
  antes: { data: string; valor: number }[];
  depois: { data: string; valor: number }[];
  situacao: 'poucas' | 'bateu' | 'naoBateu';
}

export interface Progresso {
  baixadas: number;
  /** Quantas partidas a busca vai trazer no máximo. */
  limite: number;
  segundosPorPartida: number;
  /** O relatório com o que já chegou. Nulo antes das 20 partidas. */
  parcial: Relatorio | null;
}

/** A última busca de quem já tem relatório. */
export interface Atualizacao {
  em: string;
  /** Há uma busca em andamento, ou partidas novas sendo analisadas. */
  emAndamento: boolean;
  /** Desde quando a fonte das partidas não responde. Nulo quando ela responde. */
  foraDesde: string | null;
}

export type Consulta =
  | { situacao: 'buscando'; progresso: Progresso }
  | { situacao: 'pronta'; relatorio: Relatorio; atualizacao: Atualizacao }
  /** Menos de 20 partidas no histórico: a análise não gera relatório. */
  | { situacao: 'semRelatorio'; partidas: number; atualizacao: Atualizacao }
  | { situacao: 'naoEncontrado' }
  /** A fonte das partidas não responde, e a primeira busca ainda não acabou. */
  | { situacao: 'foraDoAr'; desde: string; salvo: { em: string; relatorio: Relatorio } | null };

export interface Painel {
  consulta: Consulta;
  /** A meta assumida, uma por vez. */
  meta: Evolucao | null;
}

/** O servidor entendeu o pedido e não vai atender. */
export interface Recusa {
  erro: MotivoDaRecusa;
  /** Pronta para a tela: diz o que houve e quando tentar de novo. */
  mensagem: string;
}

export type MotivoDaRecusa =
  | 'nickInvalido'
  | 'semAutorizacao'
  | 'buscaDesligada'
  | 'muitosNicks'
  | 'muitosPedidos'
  | 'filaCheia'
  | 'atualizadoAgora'
  | 'semEspaco'
  | 'pontoSumiu'
  | 'pedidoInvalido'
  | 'naoExiste'
  | 'falhou';
