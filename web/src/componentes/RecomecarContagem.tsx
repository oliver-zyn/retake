import { useState } from 'react';
import { Botao } from './Botao';

interface Props {
  tipo: 'sobreVermelho' | 'secundario';
  aoRecomecar: () => Promise<void>;
}

/** Depois do veredito: tentar o mesmo treino outra vez. Fica dentro de uma linha de ações. */
export function RecomecarContagem({ tipo, aoRecomecar }: Props) {
  const [envio, setEnvio] = useState<'parado' | 'enviando' | 'falhou'>('parado');

  async function recomecar() {
    if (envio === 'enviando') return;
    setEnvio('enviando');
    try {
      await aoRecomecar();
      setEnvio('parado');
    } catch {
      setEnvio('falhou');
    }
  }

  return (
    <>
      <Botao tipo={tipo} aria-disabled={envio === 'enviando'} onClick={() => void recomecar()}>
        Recomeçar a contagem
      </Botao>
      <p role="status">
        {envio === 'falhou'
          ? 'Não deu para recomeçar. Tente de novo.'
          : 'Começa do zero, a partir de agora, e substitui a contagem anterior.'}
      </p>
    </>
  );
}
