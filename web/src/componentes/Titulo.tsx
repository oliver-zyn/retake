import estilo from './Titulo.module.css';

interface Props {
  children: string;
  id?: string;
  /** Tamanho de h2, para quando o destaque da tela é outro. */
  menor?: boolean;
  className?: string | undefined;
}

/** O título gigante tem até quatro linhas; o que a análise escrever maior que isso desce um tamanho. */
const cabeGigante = (texto: string) => texto.length <= 34 && Math.max(...texto.split(/\s+/).map(p => p.length)) <= 12;

export function Titulo({ children, id, menor = false, className = '' }: Props) {
  const tamanho = menor || !cabeGigante(children) ? estilo.menor : '';
  return (
    <h1 id={id} className={`${estilo.titulo} ${tamanho} ${className}`}>
      {children}
    </h1>
  );
}
