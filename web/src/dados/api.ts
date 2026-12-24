import { Recusada, type Conta, type Fonte, type Painel, type Recusa } from '.';
import { lerContaSalva, salvarConta } from './contaSalva';

/** O servidor segura a primeira resposta de um nick novo por até 8 segundos. */
const TEMPO_LIMITE = 20_000;

let conta = lerContaSalva();

export const api: Fonte = {
  contaSalva: () => conta,

  async buscaLigada() {
    return (await pedir<{ buscaLigada: boolean }>('situacao')).buscaLigada;
  },

  async analisar(nova) {
    const painel = await pedir<Painel>('analisar', { conta: nova, autorizo: true });
    if (painel.consulta.situacao !== 'naoEncontrado') lembrar(nova);
    return painel;
  },

  consultar: () => daConta<Painel>('painel'),
  atualizar: () => daConta<Painel>('atualizar'),

  async apagarTudo() {
    await daConta('apagar');
    lembrar(null);
  },
};

function lembrar(nova: Conta | null) {
  conta = nova;
  salvarConta(nova);
}

async function daConta<T = void>(caminho: string): Promise<T> {
  try {
    return await pedir<T>(caminho, { conta });
  } catch (erro) {
    // O servidor não guarda mais nada deste nick para este navegador: insistir daria sempre no mesmo.
    if (erro instanceof Recusada && erro.motivo === 'semAutorizacao') lembrar(null);
    throw erro;
  }
}

/** O nick vai sempre no corpo: endereço fica em histórico e em log. */
async function pedir<T>(caminho: string, corpo?: object): Promise<T> {
  const resposta = await fetch(`/api/${caminho}`, {
    signal: AbortSignal.timeout(TEMPO_LIMITE),
    ...(corpo && {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(corpo),
    }),
  });
  if (resposta.status === 204) return undefined as T;
  if (resposta.ok) return (await resposta.json()) as T;
  // Quando quem responde é o proxy, não o Retake, o corpo não é a nossa recusa.
  const recusa = (await resposta.json().catch(() => null)) as Partial<Recusa> | null;
  if (recusa?.erro && recusa.mensagem) throw new Recusada(recusa.erro, recusa.mensagem);
  throw new Error(`Resposta ${resposta.status}`);
}
