import type { Sinal } from '../dados';
import estilo from './Icones.module.css';

const DESENHO: Record<Sinal, React.ReactNode> = {
  forte: <path d="M8 1 15.5 14.5H.5Z" fill="currentColor" />,
  fraco: <path d="M8 15 .5 1.5h15Z" fill="currentColor" />,
  incerto: <path d="M8 1.6 14.4 8 8 14.4 1.6 8Z" fill="var(--cor-fundo)" stroke="currentColor" strokeWidth="2" />,
  igual: <path d="M1 5h14M1 11h14" stroke="currentColor" strokeWidth="2.5" />,
};

/** A forma diz o mesmo que a cor, e o que ela quer dizer está sempre escrito ao lado. */
export function Marca({
  sinal,
  className = '',
  style,
}: {
  sinal: Sinal;
  className?: string | undefined;
  style?: React.CSSProperties;
}) {
  return (
    <svg
      viewBox="0 0 16 16"
      className={`${estilo.marca} ${estilo[sinal]} ${className}`}
      style={style}
      aria-hidden="true"
    >
      {DESENHO[sinal]}
    </svg>
  );
}

export function Visto() {
  return (
    <svg viewBox="0 0 20 20" aria-hidden="true">
      <path d="m3 10.5 4.5 4.5L17 5" fill="none" stroke="currentColor" strokeWidth="2.5" />
    </svg>
  );
}
