// Única porta dos dados. As telas só conhecem a interface Fonte; hoje quem responde são os exemplos.
import type { Evolucao, Relatorio } from './contrato';

export type * from './contrato';

/** Como o nick é escrito no jogo: nick#tag. */
export type Conta = string;

export interface Progresso {
  baixadas: number;
  /** Quantas partidas a busca vai trazer no máximo. */
  limite: number;
  segundosPorPartida: number;
  /** O relatório com o que já chegou. Nulo antes das 20 partidas. */
  parcial: Relatorio | null;
}

export type Consulta =
  | { situacao: 'buscando'; progresso: Progresso }
  | { situacao: 'pronta'; relatorio: Relatorio }
  /** Menos de 20 partidas no histórico: a análise não gera relatório. */
  | { situacao: 'semRelatorio'; partidas: number }
  | { situacao: 'naoEncontrado' }
  /** A fonte das partidas não responde. */
  | { situacao: 'foraDoAr'; desde: string; salvo: { em: string; relatorio: Relatorio } | null };

export interface Painel {
  consulta: Consulta;
  /** A meta assumida, uma por vez. */
  meta: Evolucao | null;
}

export interface Fonte {
  contaSalva(): Conta | null;
  /** Registra o consentimento e começa a busca. */
  analisar(conta: Conta): Promise<Painel>;
  consultar(): Promise<Painel>;
  assumirMeta(pontoId: string): Promise<Evolucao>;
  desfazerMeta(): Promise<void>;
  apagarTudo(): Promise<void>;
}

const CHAVE = 'retake-conta';
const exemplos = () => import('./exemplos/fonte');

/** Em desenvolvimento, "?estado=nada" abre a tela já nesse estado. */
const estado = import.meta.env.DEV ? new URLSearchParams(location.search).get('estado') : null;

export const dados: Fonte = {
  contaSalva() {
    if (estado) return 'Exemplo#0000';
    try {
      return localStorage.getItem(CHAVE);
    } catch {
      return null;
    }
  },

  async analisar(conta) {
    const painel = await (await exemplos()).analisar(conta);
    if (painel.consulta.situacao !== 'naoEncontrado') guardar(conta);
    return painel;
  },

  async consultar() {
    if (import.meta.env.DEV && estado) return (await import('./exemplos/estados')).abrir(estado);
    return (await exemplos()).consultar();
  },

  async assumirMeta(pontoId) {
    return (await exemplos()).assumirMeta(pontoId);
  },

  async desfazerMeta() {
    (await exemplos()).desfazerMeta();
  },

  async apagarTudo() {
    (await exemplos()).apagarTudo();
    guardar(null);
  },
};

function guardar(conta: Conta | null) {
  try {
    if (conta) localStorage.setItem(CHAVE, conta);
    else localStorage.removeItem(CHAVE);
  } catch {
    // Sem armazenamento, a conta vale até fechar a página.
  }
}
