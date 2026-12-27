import { useState } from 'react';
import type { MelhorArma, Mira } from '../dados';
import { contagem, valor, valorCurto } from '../formato';
import { imagemDaArma } from './arte';
import { Abre } from './Detalhe';
import { palavraDo } from './Numeros';
import { alcanceDe, Regua } from './Regua';
import estilo from './Armas.module.css';

type Duelos = MelhorArma['armas'][number];
type Hs = Mira['armas'][number];

/** Uma linha por arma: quantos duelos ele ganha com ela e como está a mira. Não entra na ordem do que consertar. */
export function Armas({ escolha, mira }: { escolha: MelhorArma; mira: Mira }) {
  const { titulo, recomendada, armas, distancia } = escolha;
  const alcance = alcanceDe(mira.armas.map(a => a.margemDaDiferenca));
  return (
    <section className={estilo.bloco} aria-label="Armas">
      <h2>
        <Abre titulo={`Vandal ou Phantom? ${titulo}`} detalhe={<ComoContamosAsArmas {...{ escolha, mira }} />}>
          {recomendada ? titulo : 'Armas'}
        </Abre>
      </h2>
      {!recomendada && <p className={estilo.semEscolha}>Vandal ou Phantom? {titulo}.</p>}
      <table className={estilo.armas}>
        <thead>
          <tr>
            <th scope="col">
              <span className="so-leitor">Arma</span>
            </th>
            <th scope="col">duelos</th>
            <th scope="col">HS%</th>
          </tr>
        </thead>
        <tbody>
          {armas.map(duelos => {
            const hs = mira.armas.find(a => a.arma === duelos.arma);
            return (
              <tr key={duelos.arma}>
                <th scope="row">
                  <Abre
                    titulo={duelos.arma}
                    className={estilo.arma}
                    detalhe={<DetalheDaArma {...{ duelos, hs, alcance }} />}
                  >
                    <Imagem arma={duelos.arma} />
                    {duelos.arma}
                  </Abre>
                </th>
                <td>{duelos.taxa === null ? <small>poucos</small> : valorCurto(duelos.taxa, 'porcento')}</td>
                <td>
                  {hs && (
                    <>
                      {valorCurto(hs.valor, 'porcento')} <small>{palavraDo(hs.sinal)}</small>
                    </>
                  )}
                </td>
              </tr>
            );
          })}
        </tbody>
      </table>
      {distancia && (
        <p className={estilo.distancia}>
          <Abre
            titulo="De perto ou de longe"
            detalhe={
              <>
                <p className="lead">{distancia.frase}</p>
                <p>{distancia.conta}</p>
              </>
            }
          >
            {distancia.curta}
          </Abre>
        </p>
      )}
      {mira.faltam && <p className="apoio">{mira.faltam}</p>}
    </section>
  );
}

function Imagem({ arma }: { arma: string }) {
  const [falhou, setFalhou] = useState(false);
  const imagem = imagemDaArma(arma);
  if (!imagem || falhou) return null;
  return <img src={imagem} alt="" width="200" height="52" loading="lazy" onError={() => setFalhou(true)} />;
}

/** Como as duas contas são feitas e por que há, ou não há, uma arma recomendada. */
export function ComoContamosAsArmas({ escolha, mira }: { escolha: MelhorArma; mira: Mira }) {
  return (
    <>
      <p className="lead">{escolha.frase}</p>
      {escolha.conta && <p>{escolha.conta}</p>}
      <p>{escolha.comoContamos}</p>
      {mira.armas.length > 0 && <p>{mira.comoContamos}</p>}
    </>
  );
}

function DetalheDaArma({ duelos, hs, alcance }: { duelos: Duelos; hs: Hs | undefined; alcance: number }) {
  const { taxa, outros } = duelos;
  return (
    <>
      <p className="lead">
        {taxa === null
          ? `Só ${contagem(duelos.duelos, 'duelo', 'duelos')} contra arma forte: ainda é pouco para dizer.`
          : `Você ganha ${valor(taxa, 'porcento')} dos duelos.${outros === null ? '' : ` Os outros com ela, ${valor(outros, 'porcento')}.`}`}
      </p>
      {taxa !== null && <p>São {contagem(duelos.duelos, 'duelo', 'duelos')} contra arma forte.</p>}
      {hs && (
        <>
          <h3>HS%: {valor(hs.valor, 'porcento')}</h3>
          <p>
            {hs.veredito}. A média é {valor(hs.media, 'porcento')}.
          </p>
          <Regua diferenca={hs.valor - hs.media} margem={hs.margemDaDiferenca} sinal={hs.sinal} alcance={alcance} />
          <p>
            Em {contagem(hs.kills, 'kill', 'kills')}. {hs.detalhe} No desenho, o traço do meio é a média, e à direita
            dele é melhor.
          </p>
        </>
      )}
    </>
  );
}
