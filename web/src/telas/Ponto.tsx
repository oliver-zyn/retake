import { Termos } from '../componentes/Explica';
import { Grafico } from '../componentes/Grafico';
import { Marca, Selo, Visto } from '../componentes/Icones';
import { Titulo } from '../componentes/Titulo';
import { Treino } from '../componentes/Treino';
import type { Ponto as Dados, Unidade } from '../dados';
import { margemDaDiferenca, valor } from '../formato';
import { Link } from '../rota';
import estilo from './Ponto.module.css';

/** Os números cuja unidade não se vê no próprio número. */
const EM_QUE: Partial<Record<Unidade, string>> = {
  saldo: 'Em rounds a cada 10 partidas. ',
  porPartida: 'Por partida. ',
};

export function Ponto({ ponto }: { ponto: Dados }) {
  const { grafico, apoio, tentativas, causa, treino } = ponto;
  return (
    <>
      <div className={`dentro ${estilo.abertura}`}>
        <VoltarAoRelatorio />
        <Titulo>{ponto.titulo}</Titulo>
        <div className={estilo.frase}>
          <p className="lead">
            {ponto.frase} {ponto.efeito}
          </p>
          <Selo certeza={ponto.certeza} />
        </div>
        {ponto.porQueNaoMais && <p className="apoio respiro">{ponto.porQueNaoMais}</p>}
        <Termos ids={ponto.termos} />
      </div>

      <section className={`dentro ${estilo.bloco}`} aria-label="A prova">
        <div className={grafico ? estilo.provas : ''}>
          {grafico && <Grafico grafico={grafico} modo="prova" sinal={ponto.sinal} />}
          <ul className={estilo.fatos}>
            {!grafico && (
              <Fato
                {...ponto}
                rotuloValor="você"
                frase={`${EM_QUE[ponto.unidade] ?? ''}Com a margem de erro, a diferença vai ${margemDaDiferenca(ponto.margemDaDiferenca, ponto.unidade)}.`}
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
              <h2 id="tentativas">Testamos se é verdade</h2>
              <ul className={estilo.tentativas}>
                {tentativas.map(({ teste, resultado, resistiu }) => (
                  <li key={teste}>
                    {resistiu ? <Visto /> : <Marca sinal="incerto" decorativa />}
                    <span>
                      <span className="so-leitor">{resistiu ? 'Passou. ' : 'Não passou. '}</span>
                      <b>{teste}</b> {resultado}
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

      {treino && <Treino treino={treino} />}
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
