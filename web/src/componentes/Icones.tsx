import type { Certeza, Sinal } from '../dados';
import { useExplicacao } from './Explica';
import estilo from './Icones.module.css';

const DESENHO: Record<Sinal, React.ReactNode> = {
  forte: <path d="M8 1 15.5 14.5H.5Z" fill="currentColor" />,
  fraco: <path d="M8 15 .5 1.5h15Z" fill="currentColor" />,
  incerto: <path d="M8 1.6 14.4 8 8 14.4 1.6 8Z" fill="var(--cor-fundo)" stroke="currentColor" strokeWidth="2" />,
  igual: <path d="M1 5h14M1 11h14" stroke="currentColor" strokeWidth="2.5" />,
};

const NOME: Record<Sinal, string> = {
  forte: 'a favor',
  fraco: 'contra',
  incerto: 'incerto',
  igual: 'na média',
};

interface PropsDaMarca {
  sinal: Sinal;
  /** Quando o significado já está escrito ao lado. */
  decorativa?: boolean;
  className?: string | undefined;
  style?: React.CSSProperties;
}

export function Marca({ sinal, decorativa = false, className = '', style }: PropsDaMarca) {
  const acessivel = decorativa ? { 'aria-hidden': true } : { role: 'img', 'aria-label': NOME[sinal] };
  return (
    <svg viewBox="0 0 16 16" className={`${estilo.marca} ${estilo[sinal]} ${className}`} style={style} {...acessivel}>
      {DESENHO[sinal]}
    </svg>
  );
}

const CERTEZA: Record<Certeza, { nome: string; abertura: number; tamanho: number }> = {
  alta: { nome: 'alta', abertura: 11, tamanho: 8 },
  media: { nome: 'média', abertura: 8, tamanho: 6 },
  baixa: { nome: 'baixa', abertura: 5, tamanho: 4 },
};

interface PropsDoSelo {
  certeza: Certeza;
  /** Por que não é mais certo. Só onde a tela ainda não disse. */
  porque?: string | null;
}

/** Uma mira: fechada é certeza alta, aberta é baixa. Abre com o que a certeza quer dizer. */
export function Selo({ certeza, porque = null }: PropsDoSelo) {
  const explicacao = useExplicacao('certeza');
  const { nome, abertura, tamanho } = CERTEZA[certeza];
  const selo = (
    <>
      <svg viewBox="0 0 28 28" aria-hidden="true">
        <g stroke="currentColor" strokeWidth="3">
          {[0, 90, 180, 270].map(angulo => (
            <path key={angulo} d={`M14 ${abertura}V${abertura - tamanho}`} transform={`rotate(${angulo} 14 14)`} />
          ))}
        </g>
        {certeza === 'alta' && <circle cx="14" cy="14" r="1.5" fill="currentColor" />}
      </svg>
      Certeza {nome}
    </>
  );
  if (!explicacao) return <span className={estilo.selo}>{selo}</span>;
  return (
    <details className={estilo.certeza}>
      <summary className={estilo.selo}>{selo}</summary>
      {porque && <p>{porque}</p>}
      <p>
        {explicacao.oQueE} {explicacao.exemplo}
      </p>
    </details>
  );
}

export function Visto() {
  return (
    <svg viewBox="0 0 20 20" aria-hidden="true">
      <path d="m3 10.5 4.5 4.5L17 5" fill="none" stroke="currentColor" strokeWidth="2.5" />
    </svg>
  );
}
