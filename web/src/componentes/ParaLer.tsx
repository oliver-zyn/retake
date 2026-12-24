import { use, useState } from 'react';
import type { Relatorio } from '../dados';
import { lerUltimas, salvarUltimas } from '../filtro';
import { Explicacoes } from './Explica';
import { Filtro } from './Filtro';
import { Mapas } from './Mapas';
import { MelhorArma } from './MelhorArma';
import { Mira } from './Mira';
import { Numeros } from './Numeros';

/** O que vem depois dos conselhos, igual em toda tela com relatório. O filtro vale só daqui para baixo. */
export function ParaLer({ relatorio, nota = '' }: { relatorio: Relatorio; nota?: string }) {
  const [ultimas, setUltimas] = useState(lerUltimas);
  const explicacoes = use(Explicacoes);
  // Quem tem menos partidas que o escolhido antes, em outro relatório, vê todas.
  const corte = relatorio.filtro.cortes.find(c => c.partidas === ultimas) ?? null;
  const { numeros, melhorArma, mira, mapas } = corte ?? relatorio;
  const quais = corte ? `Últimas ${corte.partidas} partidas.` : '';

  function escolher(novas: number | null) {
    salvarUltimas(novas);
    setUltimas(novas);
  }

  return (
    <>
      <Filtro filtro={relatorio.filtro} total={relatorio.amostra.partidas} corte={corte} aoEscolher={escolher} />
      <Explicacoes value={corte?.explicacoes ?? explicacoes}>
        <Numeros
          titulo="Números principais"
          nota={quais || nota}
          numeros={numeros}
          faltam={corte?.numerosQueFaltam ?? null}
        />
      </Explicacoes>
      <MelhorArma escolha={melhorArma} nota={quais} />
      <Mira mira={mira} nota={quais} />
      <Mapas mapas={mapas} nota={quais} />
    </>
  );
}
