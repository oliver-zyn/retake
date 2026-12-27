import type { Corte } from '../dados';
import estilo from './Filtro.module.css';

interface Props {
  cortes: Corte[];
  /** De quantas das últimas partidas são os números. Nulo quando são de todas. */
  ultimas: number | null;
  aoEscolher: (ultimas: number | null) => void;
}

/** De quais partidas são os números, as armas e os mapas. Os conselhos não mudam. */
export function Filtro({ cortes, ultimas, aoEscolher }: Props) {
  return (
    <fieldset className={estilo.filtro}>
      <legend>Partidas</legend>
      {[null, ...cortes.map(c => c.partidas)].map(opcao => (
        <label key={opcao}>
          <input
            type="radio"
            name="ultimas"
            aria-label={opcao === null ? 'Todas' : `Últimas ${opcao}`}
            checked={opcao === ultimas}
            onChange={() => aoEscolher(opcao)}
          />
          <span>{opcao ?? 'Todas'}</span>
        </label>
      ))}
    </fieldset>
  );
}
