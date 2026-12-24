import type { Conta } from '.';

const CHAVE = 'retake-conta';

export function lerContaSalva(): Conta | null {
  try {
    return localStorage.getItem(CHAVE);
  } catch {
    return null;
  }
}

export function salvarConta(conta: Conta | null) {
  try {
    if (conta) localStorage.setItem(CHAVE, conta);
    else localStorage.removeItem(CHAVE);
  } catch {
    // Sem armazenamento, a conta vale até fechar a página.
  }
}
