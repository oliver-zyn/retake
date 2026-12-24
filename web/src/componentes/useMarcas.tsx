import { useEffect, useLayoutEffect, useRef, useState, type KeyboardEvent, type PointerEvent } from 'react';
import estilo from './Marcas.module.css';

export interface TextoDaDica {
  titulo: string;
  linhas: string[];
}

const DISTANCIA = 10;
const BORDA = 8;

/**
 * Leitura de um gráfico marca por marca: o ponteiro acha a mais próxima e, no teclado, as setas andam entre elas.
 * Cada marca precisa do atributo data-marca.
 */
export function useMarcas(textos: TextoDaDica[], eixo: 'x' | 'y' = 'x') {
  const grupo = useRef<HTMLDivElement>(null);
  const dica = useRef<HTMLDivElement>(null);
  const [ativa, setAtiva] = useState<number | null>(null);
  const texto = ativa === null ? undefined : textos[ativa];

  const marcas = () => [...(grupo.current?.querySelectorAll<HTMLElement>('[data-marca]') ?? [])];

  useLayoutEffect(() => {
    const marca = ativa === null ? undefined : marcas()[ativa];
    if (!marca || !dica.current) return;
    const m = marca.getBoundingClientRect();
    const d = dica.current.getBoundingClientRect();
    const esquerda = Math.min(innerWidth - d.width - BORDA, m.left + m.width / 2 - d.width / 2);
    const emCima = m.top - d.height - DISTANCIA;
    dica.current.style.left = `${Math.max(BORDA, esquerda)}px`;
    dica.current.style.top = `${emCima < BORDA ? m.bottom + DISTANCIA : emCima}px`;
  }, [ativa]);

  // A dica é fixa na janela: ao rolar ela sairia do lugar.
  useEffect(() => {
    if (ativa === null) return;
    const fechar = () => setAtiva(null);
    addEventListener('scroll', fechar, { passive: true });
    return () => removeEventListener('scroll', fechar);
  }, [ativa]);

  function maisProxima(evento: PointerEvent) {
    const distancias = marcas().map(marca => {
      const r = marca.getBoundingClientRect();
      return eixo === 'x'
        ? Math.abs(r.left + r.width / 2 - evento.clientX)
        : Math.abs(r.top + r.height / 2 - evento.clientY);
    });
    if (distancias.length > 0) setAtiva(distancias.indexOf(Math.min(...distancias)));
  }

  function aoTeclar(evento: KeyboardEvent) {
    if (evento.key === 'Escape') return setAtiva(null);
    const atual = ativa ?? -1;
    const destino = {
      ArrowRight: atual + 1,
      ArrowDown: atual + 1,
      ArrowLeft: atual - 1,
      ArrowUp: atual - 1,
      Home: 0,
      End: textos.length - 1,
    }[evento.key];
    if (destino === undefined) return;
    evento.preventDefault();
    setAtiva(Math.max(0, Math.min(textos.length - 1, destino)));
  }

  return {
    ativa,
    props: {
      ref: grupo,
      role: 'group',
      tabIndex: 0,
      'data-usando': ativa === null ? undefined : '',
      onPointerMove: maisProxima,
      onPointerDown: maisProxima,
      // No toque, levantar o dedo também é "sair", e a dica sumiria antes de ser lida.
      onPointerLeave: (e: PointerEvent) => e.pointerType === 'mouse' && setAtiva(null),
      onFocus: () => grupo.current?.matches(':focus-visible') && setAtiva(atual => atual ?? 0),
      onBlur: () => setAtiva(null),
      onKeyDown: aoTeclar,
    },
    dica: (
      <div ref={dica} className={estilo.dica} role="status" hidden={!texto}>
        {texto && (
          <>
            <b>{texto.titulo}</b>
            {texto.linhas.map(linha => (
              <span key={linha}>{linha}</span>
            ))}
          </>
        )}
      </div>
    ),
  };
}
