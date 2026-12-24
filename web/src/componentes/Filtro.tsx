import type { Corte, Filtro as Dados } from '../dados';
import { contagem, inteiro, partidas, periodo } from '../formato';
import { Secao } from './Secao';
import estilo from './Filtro.module.css';

interface Props {
  filtro: Dados;
  /** Quantas partidas há sem filtro. */
  total: number;
  /** Nulo quando são todas. */
  corte: Corte | null;
  aoEscolher: (ultimas: number | null) => void;
}

/** Abre a parte de baixo do relatório: de quais partidas são os números. Os conselhos, acima, não mudam. */
export function Filtro({ filtro: { nota, cortes }, total, corte, aoEscolher }: Props) {
  if (cortes.length === 0) return null;
  const opcoes = [
    { ultimas: null, texto: `Todas as ${inteiro(total)}` },
    ...cortes.map(c => ({ ultimas: c.partidas, texto: `Últimas ${c.partidas}` })),
  ];
  return (
    <Secao titulo="Escolha as partidas" nota={nota}>
      <fieldset className={estilo.opcoes}>
        <legend className="so-leitor">De quais partidas mostrar os números</legend>
        {opcoes.map(({ ultimas, texto }) => (
          <label key={texto}>
            <input
              type="radio"
              name="ultimas"
              checked={ultimas === (corte?.partidas ?? null)}
              onChange={() => aoEscolher(ultimas)}
            />
            {texto}
          </label>
        ))}
      </fieldset>
      <div role="status">
        {corte && (
          <>
            <p className={`lead ${estilo.resumo}`}>{corte.resumo}</p>
            <p className="apoio">
              {partidas(corte.partidas)}, {contagem(corte.amostra.vitorias, 'vitória', 'vitórias')},{' '}
              {periodo(corte.amostra.de, corte.amostra.ate)}.
            </p>
          </>
        )}
      </div>
    </Secao>
  );
}
