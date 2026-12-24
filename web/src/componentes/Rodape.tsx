import { useState } from 'react';
import { Botao } from './Botao';
import estilo from './Rodape.module.css';

interface Props {
  conta: string | null;
  aoApagar: () => Promise<void>;
}

export function Rodape({ conta, aoApagar }: Props) {
  return (
    <footer className={estilo.rodape}>
      {conta && <ApagarDados conta={conta} aoApagar={aoApagar} />}
      <p>
        O Retake não é endossado pela Riot Games e não reflete as opiniões dela nem de quem produz ou administra as
        propriedades da Riot. Riot Games e as propriedades associadas são marcas da Riot Games, Inc.
      </p>
    </footer>
  );
}

function ApagarDados({ conta, aoApagar }: { conta: string; aoApagar: () => Promise<void> }) {
  const [situacao, setSituacao] = useState<'parado' | 'apagando' | 'falhou'>('parado');

  async function apagar() {
    setSituacao('apagando');
    try {
      await aoApagar();
    } catch {
      setSituacao('falhou');
    }
  }

  return (
    <details>
      <summary>Apagar meus dados</summary>
      <p className={estilo.aviso}>Apaga as partidas guardadas, as metas e a sua autorização. Não tem volta.</p>
      <Botao tipo="secundario" disabled={situacao === 'apagando'} onClick={() => void apagar()}>
        Apagar tudo de {conta}
      </Botao>
      <p role="status">{situacao === 'falhou' && 'Não deu para apagar agora. Tente de novo.'}</p>
    </details>
  );
}
