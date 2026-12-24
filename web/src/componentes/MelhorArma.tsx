import type { MelhorArma as Dados } from '../dados';
import { contagem, valorCurto } from '../formato';
import { Secao } from './Secao';
import estilo from './MelhorArma.module.css';

/** Só para ler: responde "Vandal ou Phantom?" e não entra na ordem do que consertar. */
export function MelhorArma({ escolha, nota = '' }: { escolha: Dados; nota?: string }) {
  const { titulo, frase, recomendada, armas, conta, comoContamos } = escolha;
  return (
    <Secao titulo="Vandal ou Phantom?" nota={nota}>
      <h3>{titulo}</h3>
      <p className={`lead ${estilo.frase}`}>{frase}</p>
      <ul className={estilo.armas}>
        {armas.map(({ arma, duelos, taxa, outros }) => (
          <li key={arma} className={arma === recomendada ? estilo.recomendada : ''}>
            <span className={estilo.nome}>
              <b>{arma}</b>
              <small>{contagem(duelos, 'duelo', 'duelos')}</small>
            </span>
            {taxa === null ? (
              <span className={estilo.poucos}>poucos duelos ainda</span>
            ) : (
              <>
                <span className={estilo.trilho} aria-hidden="true">
                  <i className={estilo.barra} style={{ width: `${taxa}%` }} />
                  {outros !== null && <i className={estilo.media} style={{ left: `${outros}%` }} />}
                </span>
                <span className={estilo.taxas}>
                  <b>{valorCurto(taxa, 'porcento')}</b>
                  {outros !== null && <small>os outros nove, {valorCurto(outros, 'porcento')}</small>}
                </span>
              </>
            )}
          </li>
        ))}
      </ul>
      <p className={`apoio menor ${estilo.nota}`}>{comoContamos}</p>
      {conta && (
        <details>
          <summary>Ver a margem de erro</summary>
          <p className="apoio">{conta}</p>
        </details>
      )}
    </Secao>
  );
}
