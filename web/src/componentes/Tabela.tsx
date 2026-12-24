import estilo from './Tabela.module.css';

interface Props {
  rotulo?: string;
  colunas: string[];
  /** A primeira célula de cada linha é o nome dela. */
  linhas: { id: string; celulas: string[] }[];
  children?: React.ReactNode;
}

/** O mesmo dado do gráfico, em texto. */
export function VerTabela({ rotulo = 'Ver em tabela', colunas, linhas, children }: Props) {
  return (
    <details className={estilo.detalhe}>
      <summary>{rotulo}</summary>
      {/* Rola sozinha quando não cabe: a página nunca rola de lado. */}
      {/* oxlint-disable-next-line jsx-a11y/no-noninteractive-tabindex */}
      <div className={estilo.rola} tabIndex={0} role="region" aria-label={rotulo}>
        <table>
          <thead>
            <tr>
              {colunas.map(coluna => (
                <th key={coluna} scope="col">
                  {coluna}
                </th>
              ))}
            </tr>
          </thead>
          <tbody>
            {linhas.map(({ id, celulas: [nome, ...valores] }) => (
              <tr key={id}>
                <th scope="row">{nome}</th>
                {valores.map((valor, i) => (
                  <td key={colunas[i + 1]}>{valor}</td>
                ))}
              </tr>
            ))}
          </tbody>
        </table>
      </div>
      {children}
    </details>
  );
}
