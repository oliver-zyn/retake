import { useState } from 'react';
import { Botao } from './Botao';
import estilo from './Rodape.module.css';

interface Props {
  conta: string | null;
  /** Há um envio ou um pedido de apagar em andamento. */
  ocupado: boolean;
  aoApagar: () => Promise<void>;
}

export function Rodape({ conta, ocupado, aoApagar }: Props) {
  return (
    <footer className={estilo.rodape}>
      {conta && <ApagarDados {...{ conta, ocupado, aoApagar }} />}
      <p>
        O Retake não é endossado pela Riot Games e não reflete as opiniões dela nem de quem produz ou administra as
        propriedades da Riot. Riot Games e as propriedades associadas são marcas da Riot Games, Inc.
      </p>
    </footer>
  );
}

function ApagarDados({ conta, ocupado, aoApagar }: Props & { conta: string }) {
  const [situacao, setSituacao] = useState<'parado' | 'falhou'>('parado');

  async function apagar() {
    setSituacao('parado');
    try {
      await aoApagar();
    } catch {
      setSituacao('falhou');
    }
  }

  return (
    <details>
      <summary>Apagar meus dados</summary>
      <p className={estilo.aviso}>
        Apaga as partidas guardadas, o relatório, a meta deste navegador e a sua autorização. Não tem volta.
      </p>
      <Botao tipo="secundario" disabled={ocupado} onClick={() => void apagar()}>
        Apagar tudo de {conta}
      </Botao>
      <p role="status">{situacao === 'falhou' && 'Não deu para apagar agora. Tente de novo.'}</p>
    </details>
  );
}
