import type { Atualizacao, Relatorio } from '../dados';
import { contagem, elos, inteiro, periodo } from '../formato';
import { Link } from '../rota';
import { BuscarNovas } from './BuscarNovas';
import { Abre } from './Detalhe';
import estilo from './Topo.module.css';

export function Logo() {
  return (
    <Link href="/" className={estilo.logo}>
      Retake
    </Link>
  );
}

interface Props {
  conta: string;
  /** O que está acontecendo agora, quando não é só o relatório pronto. */
  aviso: string | null;
  /** O que está aberto. Sem ele, o nick não tem o que mostrar. */
  relatorio: Relatorio | null;
  /** Nula num relatório provisório: a busca ainda não acabou. */
  atualizacao: Atualizacao | null;
  aoBuscar: () => Promise<string | null>;
}

export function Topo({ conta, aviso, relatorio, atualizacao, aoBuscar }: Props) {
  return (
    <header className={estilo.topo}>
      <Logo />
      <div className={estilo.quem}>
        {relatorio ? (
          <Abre
            titulo={conta}
            className={estilo.nick}
            detalhe={
              <>
                <p className="lead">{elos(relatorio.amostra)}.</p>
                <p>
                  {inteiro(relatorio.amostra.partidas)} ranked,{' '}
                  {contagem(relatorio.amostra.vitorias, 'vitória', 'vitórias')},{' '}
                  {contagem(relatorio.amostra.rounds, 'round', 'rounds')},{' '}
                  {periodo(relatorio.amostra.de, relatorio.amostra.ate)}.
                </p>
                {atualizacao && (
                  <BuscarNovas jogadas={relatorio.amostra.partidas} atualizacao={atualizacao} aoBuscar={aoBuscar} />
                )}
              </>
            }
          >
            {conta}
          </Abre>
        ) : (
          <span className={estilo.nick}>{conta}</span>
        )}
        {aviso && <span className={estilo.aviso}>{aviso}</span>}
      </div>
    </header>
  );
}
