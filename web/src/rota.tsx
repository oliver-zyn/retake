import { useSyncExternalStore, type AnchorHTMLAttributes, type MouseEvent } from 'react';

export type Rota =
  | { tela: 'entrada' }
  | { tela: 'relatorio' }
  | { tela: 'ponto'; id: string }
  | { tela: 'evolucao' }
  | { tela: 'desconhecida' };

export const caminhoDoPonto = (id: string) => `/ponto/${encodeURIComponent(id)}`;

export function lerRota(caminho: string): Rota {
  const [, tela, id, ...resto] = caminho.replace(/\/+$/, '').split('/');
  if (tela === undefined) return { tela: 'entrada' };
  if (tela === 'relatorio' && id === undefined) return { tela };
  if (tela === 'evolucao' && id === undefined) return { tela };
  if (tela === 'ponto' && id && resto.length === 0) {
    try {
      return { tela, id: decodeURIComponent(id) };
    } catch {
      return { tela: 'desconhecida' };
    }
  }
  return { tela: 'desconhecida' };
}

const MUDOU = 'retake:rota';

function assinar(avisar: () => void) {
  addEventListener('popstate', avisar);
  addEventListener(MUDOU, avisar);
  return () => {
    removeEventListener('popstate', avisar);
    removeEventListener(MUDOU, avisar);
  };
}

export const useCaminho = () => useSyncExternalStore(assinar, () => location.pathname);

interface EstadoDaRota {
  /** De onde se veio dentro do site. Vazio quando a página foi aberta direto. */
  veioDe?: string;
}

const estadoDaRota = () => (history.state ?? {}) as EstadoDaRota;

export function navegar(caminho: string, { trocar = false } = {}) {
  const estado: EstadoDaRota = trocar ? estadoDaRota() : { veioDe: location.pathname };
  history[trocar ? 'replaceState' : 'pushState'](estado, '', caminho);
  dispatchEvent(new Event(MUDOU));
  if (!trocar) scrollTo(0, 0);
}

interface Props extends AnchorHTMLAttributes<HTMLAnchorElement> {
  href: string;
  /** Usa o "voltar" do navegador quando se veio de href: a página reaparece na mesma altura. */
  volta?: boolean;
}

export function Link({ href, volta = false, children, ...resto }: Props) {
  function aoClicar(evento: MouseEvent) {
    const outraAba = evento.button !== 0 || evento.metaKey || evento.ctrlKey || evento.shiftKey || evento.altKey;
    if (outraAba) return;
    evento.preventDefault();
    if (volta && estadoDaRota().veioDe === href) history.back();
    else navegar(href);
  }

  return (
    <a href={href} onClick={aoClicar} {...resto}>
      {children}
    </a>
  );
}
