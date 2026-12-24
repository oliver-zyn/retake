import type { Mapas as Dados } from '../dados';
import { contagem } from '../formato';
import { Secao } from './Secao';
import estilo from './Mapas.module.css';

type Mapa = Dados['lista'][number];

/** Com menos que isto, a análise não chama nenhum mapa de melhor nem de pior: é o MinimoNoMapa dela. */
const PARA_COMPARAR = 10;

const jogadas = ({ vitorias, derrotas, empates }: Mapa) => vitorias + derrotas + empates;
const temPoucas = (mapa: Mapa) => jogadas(mapa) < PARA_COMPARAR;

function placar({ vitorias, derrotas, empates }: Mapa): string {
  const partes = [contagem(vitorias, 'vitória', 'vitórias'), contagem(derrotas, 'derrota', 'derrotas')];
  if (empates > 0) partes.push(contagem(empates, 'empate', 'empates'));
  return partes.join(', ');
}

/** Só para ler: sem cor de forte ou fraco, porque melhor e pior mapa aqui são dado, não julgamento. */
export function Mapas({ mapas, nota = '' }: { mapas: Dados; nota?: string }) {
  const lista = mapas.lista.filter(m => jogadas(m) > 0);
  if (lista.length === 0) return null;

  const semDestaque = !mapas.melhor && !mapas.pior;
  const porque = mapas.faltam ?? 'Ainda não dá para dizer qual é o melhor e qual é o pior.';

  return (
    <Secao titulo="Mapas" nota={semDestaque ? `${nota} ${porque}`.trim() : nota}>
      <p className={estilo.legenda} aria-hidden="true">
        <span className={estilo.vitorias}>vitórias</span>
        <span className={estilo.derrotas}>derrotas</span>
        {lista.some(m => m.empates > 0) && <span className={estilo.empates}>empates</span>}
        <span className={estilo.metade}>metade das partidas</span>
        {lista.some(temPoucas) && <span className={estilo.fina}>menos de {PARA_COMPARAR} partidas</span>}
      </p>
      <ul className={estilo.lista} style={{ '--linhas': Math.ceil(lista.length / 2) } as React.CSSProperties}>
        {lista.map(mapa => (
          <li key={mapa.mapa} className={temPoucas(mapa) ? estilo.poucas : ''}>
            <span className={estilo.nome}>
              <b>{mapa.mapa}</b>
              {mapa.mapa === mapas.melhor && <small>melhor</small>}
              {mapa.mapa === mapas.pior && <small>pior</small>}
            </span>
            <span className={estilo.trilho} aria-hidden="true">
              <span className={estilo.barra}>
                {(['vitorias', 'empates', 'derrotas'] as const).map(
                  tipo => mapa[tipo] > 0 && <i key={tipo} className={estilo[tipo]} style={{ flexGrow: mapa[tipo] }} />,
                )}
              </span>
            </span>
            <span className="so-leitor">{placar(mapa)}</span>
            <span className={estilo.placar} aria-hidden="true">
              <b>{mapa.vitorias}V</b> {mapa.derrotas}D{mapa.empates > 0 && ` ${mapa.empates}E`}
            </span>
          </li>
        ))}
      </ul>
    </Secao>
  );
}
