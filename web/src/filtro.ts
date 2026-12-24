// De quantas das últimas partidas a pessoa está vendo os números. Fica na aba: recarregar ou abrir uma prova não perde a
// escolha, e numa visita nova o relatório volta a mostrar todas.
const CHAVE = 'retake-ultimas';

/** Nulo quando são todas. */
export function lerUltimas(): number | null {
  try {
    return Number(sessionStorage.getItem(CHAVE)) || null;
  } catch {
    return null;
  }
}

export function salvarUltimas(ultimas: number | null) {
  try {
    if (ultimas) sessionStorage.setItem(CHAVE, String(ultimas));
    else sessionStorage.removeItem(CHAVE);
  } catch {
    // Sem armazenamento, a escolha vale até sair da tela.
  }
}
