import estilo from './Trilha.module.css';

interface Props {
  rotulo: string;
  valor: number;
  maximo: number;
}

/** Um traço por partida. */
export function Trilha({ rotulo, valor, maximo }: Props) {
  const feito = Math.min(valor, maximo);
  return (
    <div
      className={estilo.trilha}
      style={{ '--traco': `${100 / maximo}%` } as React.CSSProperties}
      role="progressbar"
      aria-label={rotulo}
      aria-valuemin={0}
      aria-valuemax={maximo}
      aria-valuenow={feito}
    >
      {feito > 0 && (
        <i style={{ width: `${(100 * feito) / maximo}%`, '--traco': `${100 / feito}%` } as React.CSSProperties} />
      )}
    </div>
  );
}
