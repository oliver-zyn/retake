import { useId } from 'react';
import estilo from './Secao.module.css';

interface Props {
  titulo: string;
  /** Uma linha sobre como ler o bloco. */
  nota?: React.ReactNode;
  children: React.ReactNode;
}

export function Secao({ titulo, nota, children }: Props) {
  const id = useId();
  return (
    <section className={`dentro ${estilo.secao}`} aria-labelledby={id}>
      <h2 id={id}>{titulo}</h2>
      {nota && <p className={`apoio ${estilo.nota}`}>{nota}</p>}
      {children}
    </section>
  );
}
