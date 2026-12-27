// Contrato entre o servidor (C#) e as telas (React). JSON em camelCase, datas ISO com fuso, números crus: quem formata
// (vírgula, sinal, %) é a tela. Quem escreve frase é o servidor. Os testes do servidor leem este arquivo e acusam diferença.

export type Unidade = 'saldo' | 'porcento' | 'porPartida' | 'inteiro' | 'razao';
// saldo: rounds a cada 10 partidas (3.2 na tela vira "+3,2"). porcento: 0 a 100. razao: K/D.
export type Certeza = 'alta' | 'media' | 'baixa';
export type Sinal = 'fraco' | 'forte' | 'incerto' | 'igual';
export type Margem = [menor: number, maior: number]; // 95%

export interface Relatorio {
  versao: 8;
  amostra: Amostra;
  /** numeros: de 20 a 99 partidas, sem conselho. completo: 100 ou mais. */
  fase: 'numeros' | 'completo';
  faltamParaConselhos: number;
  /** Duas frases. Com menos de 100 partidas, uma só: a do ponto forte. */
  resumo: string;
  /** As ranked da última vez em que ele jogou. Não muda com o filtro. */
  ultimaSessao: UltimaSessao;
  /** 0 a 3, o que mais custa primeiro. Vazio com fase completo = "nada a consertar". */
  consertar: Ponto[];
  /** 0 a 4. */
  manter: Ponto[];
  /** 0 a 2, o mais certo primeiro. Vazio, a seção não existe. */
  lugares: Lugar[];
  numeros: Numero[];
  melhorArma: MelhorArma;
  mira: Mira;
  mapas: Mapas;
  explicacoes: Explicacao[];
  filtro: Filtro;
}

export interface Amostra {
  partidas: number;
  rounds: number;
  vitorias: number;
  de: string;
  ate: string;
  eloMenor: string;
  eloMaior: string;
}

export interface UltimaSessao {
  /** Quando começou a primeira das partidas. */
  em: string;
  /** Em ordem, uma pelo menos. */
  partidas: PartidaDaSessao[];
}

export interface PartidaDaSessao {
  mapa: string;
  /** Nulo quando a fonte das partidas não diz. */
  agente: string | null;
  /** Quem se rende perde com o placar que estiver: nem sempre o maior placar é o de quem venceu. */
  resultado: 'vitoria' | 'derrota' | 'empate';
  ganhos: number;
  perdidos: number;
  /** Só os jogados, em ordem, do ponto de vista do time dele. */
  rounds: { ganhou: boolean; lado: 'ataque' | 'defesa' }[];
}

/** Os números só das últimas partidas. Vêm todos com o relatório: trocar de corte não pede nada ao servidor. */
export interface Filtro {
  /** Até onde o filtro vale, e que os conselhos não mudam com ele. */
  nota: string;
  /** Do maior para o menor, 100, 50 e 20: só os que têm menos partidas que o relatório. */
  cortes: Corte[];
}

export interface Corte {
  partidas: number;
  amostra: Amostra;
  /** O que mudou em relação a todas as partidas. */
  resumo: string;
  numeros: Numero[];
  /** Quais números ficaram sem amostra. Nulo quando nenhum ficou. */
  numerosQueFaltam: string | null;
  melhorArma: MelhorArma;
  mira: Mira;
  mapas: Mapas;
  /** Só as dos números, com os exemplos destas partidas. */
  explicacoes: Explicacao[];
}

/** O que quer dizer cada número e cada palavra. O id é o do número, ou "saldo", "certeza" e "sessao". */
export interface Explicacao {
  id: string;
  nome: string;
  oQueE: string;
  /** Com os números de quem lê. */
  exemplo: string;
}

export interface Ponto {
  /** Estável entre relatórios, serve de endereço: "primeira-da-sessao", "agente-neon". */
  id: string;
  /** Ordem curta, no imperativo: "Aqueça antes da primeira". */
  titulo: string;
  frase: string;
  /** O principal da frase, para ficar embaixo do título. */
  curta: string;
  /** De que agente ele fala. Nulo quando não é de um só. */
  agente: string | null;
  sinal: Sinal;
  certeza: Certeza;
  /** Por que não é mais certo. Nulo na certeza alta. */
  porQueNaoMais: string | null;
  valor: number;
  referencia: number;
  rotuloValor: string; // "você", ou de que parte do jogo dele: "na primeira", "de perto"
  rotuloReferencia: string; // "nas outras", "mesma função"
  unidade: Unidade;
  margemDaDiferenca: Margem;
  /** Rounds perdidos (ou ganhos, nos fortes) a cada 10 partidas, contando quanto a situação aparece. */
  custo: number;
  /** O custo em uma frase: "Custa cerca de 2 rounds a cada 10 partidas." */
  efeito: string;
  grafico: Grafico | null;
  /** Outros números que apontam para o mesmo lado, com a ressalva quando a diferença pode ser acaso. */
  apoio: { frase: string; valor: number; referencia: number; rotuloValor: string; rotuloReferencia: string; unidade: Unidade }[];
  /** "Testamos se é verdade". */
  tentativas: { teste: string; resultado: string; resistiu: boolean }[];
  /** Os ids das explicações que ajudam a entender o ponto. */
  termos: string[];
  /** Palpite sobre a causa, sempre dito como palpite. Só em consertar. */
  causa: { palpite: string; ressalva: string } | null;
  /** A curta é o principal dele, para caber junto do conselho no celular. */
  treino: { titulo: string; frase: string; curta: string } | null;
}

/** Um lugar do mapa em que ele morre fora do normal. Não entra em consertar: vale para um lado de um mapa. */
export interface Lugar {
  /** Estável entre relatórios: "abyss-ataque-a-main". */
  id: string;
  /** "A Main, no ataque da Abyss". */
  titulo: string;
  /** O mesmo, como aviso: "Abyss, ataque: cuidado no A Main". */
  chamada: string;
  frase: string;
  /** O principal da frase, em casos em vez de taxas. */
  curta: string;
  certeza: 'alta' | 'media';
  /** Nulo na certeza alta. */
  porQueNaoMais: string | null;
  /** O que olhar no replay, com o palpite da causa. */
  rever: string;
  desenho: Desenho;
}

/** O mapa visto de cima. Os traços são o "d" de um path de SVG, prontos: um por parte, por mais mortes que haja. */
export interface Desenho {
  /** Para quem não vê o desenho. */
  descricao: string;
  /** O que são os pontos. */
  legenda: string;
  /** A área do desenho, na unidade dos traços. */
  largura: number;
  altura: number;
  /** O contorno, para preencher. */
  chao: string;
  /** Um ponto em cada morte de que a frase fala: linhas de tamanho zero, que só aparecem com a ponta redonda. */
  mortes: string;
  /** O mesmo, para as outras mortes dele no mesmo lado do mapa. */
  outras: string;
  /** Onde fica o lugar de que a frase fala. */
  lugar: { nome: string; x: number; y: number };
  /** Onde escrever a letra de cada site. */
  sites: { nome: string; x: number; y: number }[];
}

/**
 * O valor de cada barra é uma diferença, nunca a taxa: na tela, leva sinal e não leva "%". Quando as barras trazem as taxas, o
 * gráfico mostra as duas lado a lado, e o valor é a diferença das duas já arredondadas, para a conta fechar. Ou todas trazem, ou
 * nenhuma.
 */
export interface Grafico {
  titulo: string;
  legenda: string;
  unidade: Unidade;
  barras: { rotulo: string; valor: number; margem: Margem; partidas: number; destaque: boolean; taxas: Taxas | null }[];
}

/** As do jogador e dos outros nove da partida, na unidade do gráfico. */
export interface Taxas {
  voce: number;
  outros: number;
}

export interface Numero {
  id: string;
  nome: string; // ADR, ACS, K/D, KAST, HS%, FB por partida, FD por partida, Trades feitos
  /** O que é, em poucas palavras. */
  significado: string;
  valor: number;
  outros: number;
  margemDaDiferenca: Margem;
  maiorEMelhor: boolean;
  sinal: Sinal;
  /** O sinal em palavras: "Na média", "Acima, sem certeza", "Ainda não dá para dizer". */
  veredito: string;
  /** A margem de erro em uma frase. */
  detalhe: string;
  unidade: Unidade;
  /** O mesmo número em todas as partidas. Só nos cortes. Aqui forte é melhorou, fraco é piorou e igual pode ser acaso. */
  sempre: { valor: number; sinal: Sinal; veredito: string; detalhe: string } | null;
}

/** Com que arma ele ganha mais duelos contra arma forte. Só para ler: não entra na ordem do que consertar. */
export interface MelhorArma {
  /** A resposta: "Jogue de Vandal" ou "Tanto faz: escolha a que você gosta". */
  titulo: string;
  frase: string;
  /** Nula no empate e com poucos duelos. */
  recomendada: string | null;
  /** Da mais usada para a menos, com todas as que têm HS%. Taxas de 0 a 100, nulas com poucos duelos. */
  armas: { arma: string; duelos: number; taxa: number | null; outros: number | null }[];
  /** A diferença entre as duas e a margem dela. Nula com poucos duelos. */
  conta: string | null;
  /** Se ele ganha mais de perto ou de longe com a Vandal e a Phantom. Nula com poucos duelos em uma das distâncias. */
  distancia: { frase: string; curta: string; conta: string } | null;
  comoContamos: string;
}

/** HS% só de Vandal, Phantom, Guardian e Sheriff. Sem conselho aqui: quando há, ele vira um Ponto em consertar. */
export interface Mira {
  armas: { arma: string; valor: number; media: number; margemDaDiferenca: Margem; kills: number; sinal: Sinal; veredito: string; detalhe: string }[];
  /** Nos cortes, as armas que têm HS% em todas as partidas e nestas não. */
  faltam: string | null;
  /** O que o HS% de uma arma conta e com quem é comparado. */
  comoContamos: string;
}

/** Só para ler, sem conselho. Do melhor para o pior. */
export interface Mapas {
  lista: { mapa: string; vitorias: number; derrotas: number; empates: number }[];
  /** Nulos se nenhum mapa tem partidas bastantes ou se todos empatam. */
  melhor: string | null;
  pior: string | null;
  /** Nos cortes, por que não há melhor nem pior quando em todas as partidas há. */
  faltam: string | null;
}

export interface Progresso {
  baixadas: number;
  /** Quantas partidas a busca vai trazer no máximo. */
  limite: number;
  /** Nulo quando não há busca na fila: não se sabe quanto falta. */
  segundosPorPartida: number | null;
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
  | 'pedidoInvalido'
  | 'naoExiste'
  | 'falhou';
