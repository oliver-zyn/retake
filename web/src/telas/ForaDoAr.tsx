import { useEffect, useState } from 'react';
import { Botao } from '../componentes/Botao';
import { Titulo } from '../componentes/Titulo';
import type { Relatorio } from '../dados';
import { deQuando, desdeQuando } from '../formato';
import { SEGUNDOS_ATE_TENTAR } from '../useRetake';

interface Props {
  /** Desde quando a fonte das partidas não responde. Nulo quando quem não respondeu foi o próprio Retake. */
  desde: string | null;
  /** O que o Retake disse, quando respondeu que não dá. */
  recusa?: string | null;
  salvo: { em: string; relatorio: Relatorio } | null;
  /** Consultas já terminadas: cada uma recomeça a contagem. */
  respostas: number;
  aoTentar: () => Promise<boolean>;
  aoAbrir: (relatorio: Relatorio) => void;
}

export function ForaDoAr({ desde, recusa = null, salvo, respostas, aoTentar, aoAbrir }: Props) {
  const [aoChegar] = useState(respostas);
  const [tentando, setTentando] = useState(false);

  async function tentar() {
    setTentando(true);
    await aoTentar();
    setTentando(false);
  }

  return (
    <div className="dentro abertura">
      <Titulo>
        {desde ? 'A fonte das partidas caiu' : recusa ? 'Agora não dá para abrir' : 'O Retake não respondeu'}
      </Titulo>
      <p className="lead respiro">
        O problema não é o seu nick.{' '}
        {desde
          ? `O serviço que entrega as partidas não responde desde ${desdeQuando(desde)}.`
          : (recusa ?? 'Pode ser a sua conexão ou o nosso servidor.')}{' '}
        Tentamos de novo sozinhos em <Contagem key={respostas} /> s, e nada do que já foi baixado se perde.
      </p>
      <div className="acoes">
        <Botao disabled={tentando} onClick={() => void tentar()}>
          Tentar agora
        </Botao>
        {salvo && (
          <Botao tipo="secundario" onClick={() => aoAbrir(salvo.relatorio)}>
            Abrir o relatório {deQuando(salvo.em)}
          </Botao>
        )}
        <p role="status">{respostas > aoChegar && !tentando && 'Tentamos agora: ainda sem resposta.'}</p>
      </div>
    </div>
  );
}

/** Só mostra o tempo: quem tenta de novo é o useRetake, que segue mesmo com esta tela fechada. */
function Contagem() {
  const [segundos, setSegundos] = useState(SEGUNDOS_ATE_TENTAR);
  useEffect(() => {
    const id = setInterval(() => setSegundos(s => Math.max(1, s - 1)), 1000);
    return () => clearInterval(id);
  }, []);
  return segundos;
}
