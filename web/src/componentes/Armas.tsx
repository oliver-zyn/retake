import type { MelhorArma, Mira } from '../dados';
import { contagem, valor, valorCurto } from '../formato';
import { Marca } from './Icones';
import { alcanceDe, Regua } from './Regua';
import { Secao } from './Secao';
import estilo from './Armas.module.css';

type Duelos = MelhorArma['armas'][number];
type Hs = Mira['armas'][number];

interface Props {
  escolha: MelhorArma;
  mira: Mira;
  nota?: string;
}

interface PropsDaArma {
  duelos: Duelos;
  hs?: Hs | undefined;
  recomendada: boolean;
}

/**
 * Uma linha por arma: quantos duelos ele ganha com ela e como está a mira. Embaixo, se ele ganha mais de perto ou de longe.
 * Não entra na ordem do que consertar.
 */
export function Armas({ escolha, mira, nota = '' }: Props) {
  const alcance = alcanceDe(mira.armas.map(a => a.margemDaDiferenca));
  return (
    <Secao titulo="Armas" nota={nota}>
      <h3>Vandal ou Phantom? {escolha.titulo}</h3>
      <p className={`lead ${estilo.frase}`}>{escolha.frase}</p>
      <ul className={estilo.armas}>
        {escolha.armas.map(duelos => {
          const hs = mira.armas.find(a => a.arma === duelos.arma);
          const recomendada = duelos.arma === escolha.recomendada;
          return (
            <li key={duelos.arma}>
              {hs ? (
                <details>
                  <summary className={estilo.linha}>
                    <Arma {...{ duelos, hs, recomendada }} />
                  </summary>
                  <div className={estilo.aberta}>
                    <Regua
                      diferenca={hs.valor - hs.media}
                      margem={hs.margemDaDiferenca}
                      sinal={hs.sinal}
                      alcance={alcance}
                    />
                    <p className="apoio menor">
                      HS% em {contagem(hs.kills, 'kill', 'kills')}. {hs.detalhe} No desenho, o traço do meio é a média,
                      e à direita dele é melhor.
                    </p>
                  </div>
                </details>
              ) : (
                <div className={estilo.linha}>
                  <Arma {...{ duelos, recomendada }} />
                </div>
              )}
            </li>
          );
        })}
      </ul>
      {escolha.distancia && <p className="respiro">{escolha.distancia.frase}</p>}
      {mira.faltam && <p className="apoio respiro">{mira.faltam}</p>}
      <details className={estilo.como}>
        <summary>Como contamos</summary>
        <p>{escolha.comoContamos}</p>
        {escolha.conta && <p>{escolha.conta}</p>}
        {escolha.distancia && <p>{escolha.distancia.conta}</p>}
        {mira.armas.length > 0 && <p>{mira.comoContamos}</p>}
      </details>
    </Secao>
  );
}

function Arma({ duelos: { arma, duelos, taxa, outros }, hs, recomendada }: PropsDaArma) {
  return (
    <>
      <span className={estilo.nome}>
        <b>{arma}</b>
        {recomendada && <small>recomendada</small>}
        <small>{contagem(duelos, 'duelo', 'duelos')}</small>
      </span>
      <span className={estilo.medida}>
        {taxa === null ? (
          <small>poucos duelos ainda</small>
        ) : (
          <>
            <b>{valorCurto(taxa, 'porcento')}</b>
            <small>dos duelos</small>
            {outros !== null && <small>outros {valorCurto(outros, 'porcento')}</small>}
          </>
        )}
      </span>
      {hs && (
        <>
          <span className={estilo.medida}>
            <b>{valor(hs.valor, 'porcento')}</b>
            <small>de HS%</small>
            <small>média {valor(hs.media, 'porcento')}</small>
          </span>
          <span className={estilo.veredito}>
            <Marca sinal={hs.sinal} decorativa /> <small>HS%</small> {hs.veredito}
          </span>
        </>
      )}
    </>
  );
}
