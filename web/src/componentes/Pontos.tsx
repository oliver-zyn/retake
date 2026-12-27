import type { Ponto } from '../dados';
import { caminhoDoPonto, Link } from '../rota';
import { Abre } from './Detalhe';
import { DizerCerteza, Termos } from './Explica';
import { Rosto } from './Rosto';
import estilo from './Pontos.module.css';

export const SEM_CERTEZA = 'Ainda sem certeza.';

const temProva = ({ grafico, apoio, tentativas, causa, treino }: Ponto) =>
  Boolean(grafico || apoio.length || tentativas.length || causa || treino);

/** Os pontos que não abrem o relatório, a consertar ou a manter. */
export function Pontos({ titulo, pontos, marcado = false }: { titulo: string; pontos: Ponto[]; marcado?: boolean }) {
  if (pontos.length === 0) return null;
  return (
    <section className={marcado ? estilo.olhar : estilo.manter} aria-label={titulo}>
      <h2 className={marcado ? 'marcado' : ''}>{titulo}</h2>
      <ul>
        {pontos.map(ponto => (
          <li key={ponto.id}>
            {ponto.agente && <Rosto agente={ponto.agente} />}
            <div>
              <h3>
                <AbrePonto ponto={ponto} className="esticado" />
              </h3>
              <p>
                {ponto.curta}
                {ponto.certeza === 'baixa' && ` ${SEM_CERTEZA}`}
              </p>
            </div>
          </li>
        ))}
      </ul>
    </section>
  );
}

/** O título de um ponto, que abre a frase inteira, o custo, o treino, a certeza e o caminho para a prova. */
export function AbrePonto({ ponto, className }: { ponto: Ponto; className?: string }) {
  const { titulo, frase, efeito, treino, certeza, porQueNaoMais, termos } = ponto;
  return (
    <Abre
      titulo={titulo}
      ponto={ponto.id}
      className={className}
      detalhe={
        <>
          <p className="lead">{frase}</p>
          <p>{efeito}</p>
          {temProva(ponto) && (
            <p>
              <Link href={caminhoDoPonto(ponto.id)} className={estilo.prova}>
                Ver a prova
              </Link>
            </p>
          )}
          {treino && (
            <>
              <h3>Treino: {treino.titulo}</h3>
              <p>{treino.frase}</p>
            </>
          )}
          <DizerCerteza certeza={certeza} porque={porQueNaoMais} />
          <Termos ids={termos} />
        </>
      }
    >
      {titulo}
    </Abre>
  );
}
