import estilo from './Plano.module.css';

interface Props {
  children: React.ReactNode;
  className?: string | undefined;
  /** Id do título que dá nome à região. */
  titulo?: string;
  /** Abre da esquerda ao aparecer. Uma entrada por tela. */
  entra?: boolean;
  corte?: 'embaixo' | 'emCima';
}

/** O bloco vermelho: no máximo um por tela, e só onde há algo a fazer. */
export function Plano({ children, className = '', titulo, entra = false, corte = 'embaixo' }: Props) {
  return (
    <section
      aria-labelledby={titulo}
      className={`${estilo.plano} ${estilo[corte]} ${entra ? estilo.entra : ''} ${className}`}
    >
      {children}
    </section>
  );
}
