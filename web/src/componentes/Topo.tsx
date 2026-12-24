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
}

export function Topo({ conta, detalhe }: Props) {
  return (
    <header className={estilo.topo}>
      <Logo />
      <div className={estilo.quem}>
        <b>{conta}</b>
        {detalhe && <span>{detalhe}</span>}
      </div>
    </header>
  );
}
