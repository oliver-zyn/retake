import { TreinoEMeta } from '../componentes/BlocoDoTreino';
import { Grafico } from '../componentes/Grafico';
import { Marca, Selo, Visto } from '../componentes/Icones';
import { Titulo } from '../componentes/Titulo';
import type { Evolucao, Ponto as Dados } from '../dados';
import { margemDaDiferenca, valor } from '../formato';
import { Link } from '../rota';
import estilo from './Ponto.module.css';

interface Props {
  ponto: Dados;
  meta: Evolucao | null;
  aoAssumir: () => Promise<void>;
  aoDesfazer: () => Promise<void>;
}

export function Ponto({ ponto, meta, aoAssumir, aoDesfazer }: Props) {
  const { grafico, apoio, tentativas, causa } = ponto;
  const alvo = ponto.meta && ponto.meta.unidade === grafico?.unidade ? ponto.meta.alvo : null;
  return (
    <>
      <div className={`dentro ${estilo.abertura}`}>
        <VoltarAoRelatorio />
        <Titulo>{ponto.titulo}</Titulo>
        <div className={estilo.frase}>
          <p className="lead">{ponto.frase}</p>
          <Selo certeza={ponto.certeza} />
        </div>
        {ponto.porQueNaoMais && <p className="apoio respiro">{ponto.porQueNaoMais}</p>}
      </div>

      <section className={`dentro ${estilo.bloco}`} aria-label="A prova">
        <div className={grafico ? estilo.provas : ''}>
          {grafico && <Grafico grafico={grafico} modo="prova" meta={alvo} />}
          <ul className={estilo.fatos}>
            {!grafico && (
              <Fato
                {...ponto}
                rotuloValor="você"
                frase={`Diferença ${margemDaDiferenca(ponto.margemDaDiferenca, ponto.unidade)}, com margem de 95%.`}
              />
            )}
            {apoio.map(fato => (
              <Fato key={fato.frase} {...fato} />
            ))}
          </ul>
        </div>
      </section>

      {(tentativas.length > 0 || causa) && (
        <div className={`dentro ${estilo.bloco} ${estilo.duplo}`}>
          {tentativas.length > 0 && (
            <section aria-labelledby="tentativas">
              <h2 id="tentativas">Tentamos derrubar</h2>
              <ul className={estilo.tentativas}>
                {tentativas.map(({ teste, resultado, resistiu }) => (
                  <li key={teste}>
                    {resistiu ? <Visto /> : <Marca sinal="incerto" decorativa />}
                    <span>
                      <span className="so-leitor">{resistiu ? 'Resistiu. ' : 'Não resistiu. '}</span>
                      <b>{teste}:</b> {resultado}
                    </span>
                  </li>
                ))}
              </ul>
            </section>
          )}
          {causa && (
            <section aria-labelledby="causa">
              <h2 id="causa">Causa provável</h2>
              <div className={estilo.palpite}>
                <p className="lead">
                  <b>É um palpite:</b> {causa.palpite}
                </p>
                <p className="apoio respiro">{causa.ressalva}</p>
              </div>
            </section>
          )}
        </div>
      )}

      <TreinoEMeta {...{ ponto, meta, aoAssumir, aoDesfazer }} />
    </>
  );
}

type PropsDoFato = Pick<
  Dados['apoio'][number],
  'frase' | 'valor' | 'referencia' | 'rotuloValor' | 'rotuloReferencia' | 'unidade'
>;

function Fato({ frase, valor: v, referencia, rotuloValor, rotuloReferencia, unidade }: PropsDoFato) {
  return (
    <li>
      <div className={estilo.par}>
        <span>
          <b>{valor(v, unidade)}</b> {rotuloValor}
        </span>
        <span>
          <b>{valor(referencia, unidade)}</b> {rotuloReferencia}
        </span>
      </div>
      <p>{frase}</p>
    </li>
  );
}

export function PontoSumiu() {
  return (
    <div className="dentro abertura">
      <Titulo>Esse ponto saiu do relatório</Titulo>
      <p className="lead respiro">Com as partidas novas ele deixou de se sustentar, ou o endereço está errado.</p>
      <div className="acoes">
        <VoltarAoRelatorio />
      </div>
    </div>
  );
}

function VoltarAoRelatorio() {
  return (
    <Link href="/relatorio" volta className={estilo.volta}>
      Voltar ao relatório
    </Link>
  );
}
