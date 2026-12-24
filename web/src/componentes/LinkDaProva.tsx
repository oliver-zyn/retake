import type { Ponto } from '../dados';
import { caminhoDoPonto, Link } from '../rota';
import estilo from './LinkDaProva.module.css';

const temProva = ({ grafico, apoio, tentativas, causa, treino, meta }: Ponto) =>
  Boolean(grafico || apoio.length || tentativas.length || causa || treino || meta);

export function LinkDaProva({ ponto }: { ponto: Ponto }) {
  if (!temProva(ponto)) return null;
  return (
    <Link href={caminhoDoPonto(ponto.id)} className={estilo.link}>
      Ver a prova<span className="so-leitor">: {ponto.titulo}</span>
    </Link>
  );
}
