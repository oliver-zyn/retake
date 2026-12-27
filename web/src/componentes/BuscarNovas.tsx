import { useState } from 'react';
import type { Atualizacao } from '../dados';
import { desdeQuando, partidas, quando } from '../formato';
import { Botao } from './Botao';

interface Props {
  jogadas: number;
  atualizacao: Atualizacao;
  /** Devolve por que não deu para buscar, ou nulo quando deu. */
  aoBuscar: () => Promise<string | null>;
}

/** De quando são as partidas, e o pedido para trazer as novas. */
export function BuscarNovas({ jogadas, atualizacao, aoBuscar }: Props) {
  const { em, emAndamento, foraDesde } = atualizacao;
  // Guarda de que busca era a data: quando ela muda, a que foi pedida aqui acabou.
  const [pedidaEm, setPedidaEm] = useState<string | null>(null);
  const [recusa, setRecusa] = useState<string | null>(null);
  const [pedindo, setPedindo] = useState(false);

  async function buscar() {
    setRecusa(null);
    setPedidaEm(em);
    setPedindo(true);
    setRecusa(await aoBuscar());
    setPedindo(false);
  }

  function situacao() {
    if (recusa) return recusa;
    if (foraDesde) {
      return `A fonte das partidas não responde desde ${desdeQuando(foraDesde)}. Este é o último relatório, com as partidas buscadas ${quando(em)}. Tentamos de novo sozinhos.`;
    }
    if (pedindo || emAndamento) return 'Buscando partidas novas…';
    if (pedidaEm && pedidaEm !== em) return `Busca feita: ${partidas(jogadas)} no histórico.`;
    return `Partidas buscadas ${quando(em)}.`;
  }

  return (
    <div className="acoes">
      <Botao tipo="secundario" disabled={pedindo || (emAndamento && !foraDesde)} onClick={() => void buscar()}>
        Buscar partidas novas
      </Botao>
      <p role="status">{situacao()}</p>
    </div>
  );
}
