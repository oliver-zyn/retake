import type { Ponto } from '../dados';
import { Plano } from './Plano';
import estilo from './Treino.module.css';

/** Na página da prova: o que treinar. */
export function Treino({ treino }: { treino: NonNullable<Ponto['treino']> }) {
  return (
    <Plano className={estilo.bloco}>
      <div className={`dentro ${estilo.dentro}`}>
        <p className={estilo.rotulo}>Treino</p>
        <h2>{treino.titulo}</h2>
        <p className="lead">{treino.frase}</p>
      </div>
    </Plano>
  );
}
