import type { Mapas as Dados } from '../dados';
import { contagem, partidas } from '../formato';
import { Secao } from './Secao';
import estilo from './Mapas.module.css';

type Mapa = Dados['lista'][number];

const jogadas = ({ vitorias, derrotas, empates }: Mapa) => vitorias + derrotas + empates;

function placar({ vitorias, derrotas, empates }: Mapa): string {
  const partes = [contagem(vitorias, 'vitória', 'vitórias'), contagem(derrotas, 'derrota', 'derrotas')];
  if (empates > 0) partes.push(contagem(empates, 'empate', 'empates'));
  return partes.join(', ');
}

/** Só para ler: sem cor de forte ou fraco, porque melhor e pior mapa aqui são dado, não julgamento. */
export function Mapas({ mapas, nota = '' }: { mapas: Dados; nota?: string }) {
  const lista = mapas.lista.filter(m => jogadas(m) > 0);
  if (lista.length === 0) return null;

  const achar = (nome: string | null) => lista.find(m => m.mapa === nome);
  const destaques = [
    { rotulo: 'Melhor', mapa: achar(mapas.melhor) },
    { rotulo: 'Pior', mapa: achar(mapas.pior) },
  ].flatMap(({ rotulo, mapa }) => (mapa ? [{ rotulo, mapa }] : []));
  const maisJogado = Math.max(...lista.map(jogadas));
  const porque = mapas.faltam ?? 'Ainda não dá para dizer qual é o melhor e qual é o pior.';
  const temEmpate = lista.some(m => m.empates > 0);

  return (
    <Secao titulo="Mapas" nota={destaques.length === 0 ? `${nota} ${porque}`.trim() : nota}>
      {destaques.length > 0 && (
        <ul className={estilo.destaques}>
          {destaques.map(({ rotulo, mapa }) => (
            <li key={rotulo}>
              <p>{rotulo}</p>
              <h3 className="numerao">{mapa.mapa}</h3>
              <p>{placar(mapa)}</p>
              <p className="apoio">em {partidas(jogadas(mapa))}</p>
            </li>
          ))}
        </ul>
      )}
      <p className={estilo.legenda} aria-hidden="true">
        <span className={estilo.vitorias}>vitórias</span>
        <span className={estilo.derrotas}>derrotas</span>
        {temEmpate && <span className={estilo.empates}>empates</span>}
      </p>
      <ul className={estilo.lista}>
        {lista.map(mapa => (
          <li key={mapa.mapa}>
            <b>{mapa.mapa}</b>
            <span className={estilo.trilho} aria-hidden="true">
              <span className={estilo.barra} style={{ width: `${(100 * jogadas(mapa)) / maisJogado}%` }}>
                {(['vitorias', 'derrotas', 'empates'] as const).map(
                  tipo => mapa[tipo] > 0 && <i key={tipo} className={estilo[tipo]} style={{ flexGrow: mapa[tipo] }} />,
                )}
              </span>
            </span>
            <span>{placar(mapa)}</span>
            <span className={estilo.total}>{partidas(jogadas(mapa))}</span>
          </li>
        ))}
      </ul>
    </Secao>
  );
}
