import { useEffect, useState } from 'react';
import { Botao } from '../componentes/Botao';
import { Titulo } from '../componentes/Titulo';
import type { Relatorio } from '../dados';
import { deQuando, hora } from '../formato';

const INTERVALO = 45;

interface Props {
  /** Desde quando a fonte das partidas não responde. Nulo quando quem não respondeu foi o próprio Retake. */
  desde: string | null;
  salvo: { em: string; relatorio: Relatorio } | null;
  aoTentar: () => Promise<boolean>;
  aoAbrir: (relatorio: Relatorio) => void;
}

export function ForaDoAr({ desde, salvo, aoTentar, aoAbrir }: Props) {
  const [segundos, setSegundos] = useState(INTERVALO);
  const [tentativa, setTentativa] = useState<'nenhuma' | 'tentando' | 'semResposta'>('nenhuma');

  async function tentar() {
    setTentativa('tentando');
    await aoTentar();
    setTentativa('semResposta');
    setSegundos(INTERVALO);
  }

  // Sem lista de dependências: cada segundo que passa agenda o próximo.
  useEffect(() => {
    if (tentativa === 'tentando') return;
    const id = setTimeout(() => (segundos > 1 ? setSegundos(segundos - 1) : void tentar()), 1000);
    return () => clearTimeout(id);
  });

  return (
    <div className="dentro abertura">
      <Titulo>{desde ? 'A fonte das partidas caiu' : 'O Retake não respondeu'}</Titulo>
      <p className="lead respiro">
        O problema não é o seu nick.{' '}
        {desde
          ? `O serviço que entrega as partidas não responde desde as ${hora(desde)}.`
          : 'Pode ser a sua conexão ou o nosso servidor.'}{' '}
        Tentamos de novo sozinhos em {segundos} s, e nada do que já foi baixado se perde.
      </p>
      <div className="acoes">
        <Botao disabled={tentativa === 'tentando'} onClick={() => void tentar()}>
          Tentar agora
        </Botao>
        {salvo && (
          <Botao tipo="secundario" onClick={() => aoAbrir(salvo.relatorio)}>
            Abrir o relatório {deQuando(salvo.em)}
          </Botao>
        )}
        <p role="status">{tentativa === 'semResposta' && 'Tentamos agora: ainda sem resposta.'}</p>
      </div>
    </div>
  );
}
