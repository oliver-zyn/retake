import { useState } from 'react';
import { retratoDe } from './arte';
import estilo from './Rosto.module.css';

/** Só ilustra: o nome do agente está sempre escrito ao lado. */
export function Rosto({ agente, className = '' }: { agente: string | null; className?: string | undefined }) {
  const [falhou, setFalhou] = useState<string>();
  const retrato = agente ? retratoDe(agente) : undefined;
  if (retrato && retrato !== falhou) {
    return (
      <img
        className={`${estilo.rosto} ${className}`}
        src={retrato}
        alt=""
        width="168"
        height="168"
        loading="lazy"
        onError={() => setFalhou(retrato)}
      />
    );
  }
  return (
    <svg className={`${estilo.rosto} ${className}`} viewBox="0 0 56 56" aria-hidden="true">
      <path
        className={estilo.ombro}
        d="M3 56l3.5-12L20 37.5V31L15.5 24l1-13L25 4.5h9L41 11l.5 14L37 31.5v6L50.5 44 54 56z"
      />
      <path className={estilo.luz} d="M34 4.5L41 11l.5 14L37 31.5v6L50.5 44 54 56H39l-6-17 2-9 1.5-14z" />
      <text x="28" y="53" textAnchor="middle">
        {agente?.slice(0, 2)}
      </text>
    </svg>
  );
}
