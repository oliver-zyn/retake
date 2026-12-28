import { DizerCerteza, Termos } from '../componentes/Explica';
import { Grafico } from '../componentes/Grafico';
import { Marca, Visto } from '../componentes/Icones';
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
      <div className={`faixa preta abertura ${estilo.abertura}`}>
        <VoltarAoRelatorio />
        <h1>{ponto.titulo}</h1>
        <p className="lead">
          {ponto.frase} {ponto.efeito}
        </p>
      </div>

      <section className={`faixa ${grafico ? estilo.provas : ''}`} aria-label="A prova">
        {grafico && <Grafico grafico={grafico} sinal={ponto.sinal} />}
        {(!grafico || apoio.length > 0) && (
          <ul className={estilo.fatos}>
            {!grafico && (
              <Fato
                {...ponto}
                frase={`${EM_QUE[ponto.unidade] ?? ''}Com a margem de erro, a diferença vai ${margemDaDiferenca(ponto.margemDaDiferenca, ponto.unidade)}.`}
              />
            )}
            {apoio.map(fato => (
              <Fato key={fato.frase} {...fato} />
            ))}
          </ul>
        )}
      </section>

      <div className={`faixa ${estilo.duplo}`}>
        {treino && (
          <section aria-labelledby="treino">
            <h2 id="treino" className="marcado">
              Treino: {treino.titulo}
            </h2>
            <p className="lead">{treino.frase}</p>
          </section>
        )}
        {causa && (
          <section aria-labelledby="causa">
            <h2 id="causa">Causa provável</h2>
            <p className="lead">
              <b>É um palpite:</b> {causa.palpite}
            </p>
            <p className="apoio">{causa.ressalva}</p>
          </section>
        )}
        {tentativas.length > 0 && (
          <section aria-labelledby="tentativas">
            <h2 id="tentativas">Testamos se é verdade</h2>
            <ul className={estilo.tentativas}>
              {tentativas.map(({ teste, resultado, resistiu }) => (
                <li key={teste}>
                  {resistiu ? <Visto /> : <Marca sinal="incerto" />}
                  <span>
                    <span className="so-leitor">{resistiu ? 'Passou. ' : 'Não passou. '}</span>
                    <b>{teste}</b> {resultado}
                  </span>
                </li>
              ))}
            </ul>
          </section>
        )}
        <section aria-label="Certeza">
          <DizerCerteza certeza={ponto.certeza} porque={ponto.porQueNaoMais} nivel="h2" />
          <Termos ids={ponto.termos} />
        </section>
      </div>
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
    <>
      <div className="faixa preta abertura">
        <h1>Esse ponto saiu do relatório</h1>
        <p className="lead respiro">Com as partidas novas ele deixou de se sustentar, ou o endereço está errado.</p>
      </div>
      <div className="faixa">
        <VoltarAoRelatorio />
      </div>
    </>
  );
}

function VoltarAoRelatorio() {
  return (
    <Link href="/relatorio" volta className={estilo.volta}>
      Voltar ao relatório
    </Link>
  );
}
