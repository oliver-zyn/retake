import { Link } from '../rota';
import estilo from './Topo.module.css';

export function Logo() {
  return (
    <Link href="/" className={estilo.logo}>
      Retake
    </Link>
  );
}

interface Props {
  conta: string;
  /** Elo, ou o que está acontecendo agora. */
  detalhe: string | null;
  atual: 'relatorio' | 'evolucao' | null;
}

export function Topo({ conta, detalhe, atual }: Props) {
  const aba = (tela: 'relatorio' | 'evolucao', nome: string) => (
    <Link href={`/${tela}`} aria-current={atual === tela ? 'page' : undefined}>
      {nome}
    </Link>
  );
  return (
    <header className={estilo.topo}>
      <Logo />
      <nav aria-label="Principal">
        {aba('relatorio', 'Relatório')}
        {aba('evolucao', 'Evolução')}
      </nav>
      <div className={estilo.quem}>
        <b>{conta}</b>
        {detalhe && <span>{detalhe}</span>}
      </div>
    </header>
  );
}
