import { use, useState } from 'react';
import type { Relatorio } from '../dados';
import { lerUltimas, salvarUltimas } from '../filtro';
import { contagem, partidas, periodo } from '../formato';
import { Armas } from './Armas';
import { Explicacoes } from './Explica';
import { Filtro } from './Filtro';
import { Mapas } from './Mapas';
import { Numeros } from './Numeros';
import estilo from './ParaLer.module.css';

/** O que vem depois dos conselhos, igual em toda tela com relatório. O filtro vale só daqui para baixo. */
export function ParaLer({ relatorio }: { relatorio: Relatorio }) {
  const [ultimas, setUltimas] = useState(lerUltimas);
  const explicacoes = use(Explicacoes);
  const { cortes } = relatorio.filtro;
  // Quem tem menos partidas que o escolhido antes, em outro relatório, vê todas.
  const corte = cortes.find(c => c.partidas === ultimas) ?? null;
  const { numeros, melhorArma, mira, mapas } = corte ?? relatorio;

  function escolher(novas: number | null) {
    salvarUltimas(novas);
    setUltimas(novas);
  }

  return (
    // Os números de cada corte têm os seus exemplos; o resto das palavras é o do relatório.
    <Explicacoes value={[...(corte?.explicacoes ?? []), ...explicacoes]}>
      <Numeros
        titulo="Seus números"
        numeros={numeros}
        faltam={corte?.numerosQueFaltam ?? null}
        filtro={cortes.length > 0 && <Filtro cortes={cortes} ultimas={corte?.partidas ?? null} aoEscolher={escolher} />}
        nota={
          <div role="status">
            {corte && (
              <p className={estilo.nota}>
                {corte.resumo} {partidas(corte.partidas)}, {contagem(corte.amostra.vitorias, 'vitória', 'vitórias')},{' '}
                {periodo(corte.amostra.de, corte.amostra.ate)}.
              </p>
            )}
          </div>
        }
      />
      <div className={`secao ${estilo.tabelas}`}>
        <Armas escolha={melhorArma} mira={mira} />
        <Mapas mapas={mapas} />
      </div>
    </Explicacoes>
  );
}
