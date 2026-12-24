// Única porta dos dados. As telas só conhecem a interface Fonte.
import type { Evolucao, MotivoDaRecusa, Painel } from './contrato';

export type * from './contrato';

/** Como o nick é escrito no jogo: nick#tag. */
export type Conta = string;

export interface Fonte {
  contaSalva(): Conta | null;
  /** Falso quando o servidor não tem como buscar partidas: só mostra relatório que já existe. */
  buscaLigada(): Promise<boolean>;
  /** Registra o consentimento e começa a busca. */
  analisar(conta: Conta): Promise<Painel>;
  consultar(): Promise<Painel>;
  /** Busca partidas novas agora. */
  atualizar(): Promise<Painel>;
  assumirMeta(pontoId: string): Promise<Evolucao>;
  desfazerMeta(): Promise<void>;
  apagarTudo(): Promise<void>;
}

/** O servidor respondeu que não vai atender. A mensagem vem dele, pronta para a tela. */
export class Recusada extends Error {
  readonly motivo: MotivoDaRecusa;

  constructor(motivo: MotivoDaRecusa, mensagem: string) {
    super(mensagem);
    this.motivo = motivo;
  }
}
