import type { Relatorio } from '../dados';
import { Mapas } from './Mapas';
import { MelhorArma } from './MelhorArma';
import { Mira } from './Mira';
import { Numeros } from './Numeros';

/** O que vem depois dos conselhos, igual em toda tela com relatório. */
export function ParaLer({ relatorio, nota = '' }: { relatorio: Relatorio; nota?: string }) {
  return (
    <>
      <MelhorArma escolha={relatorio.melhorArma} />
      <Mira mira={relatorio.mira} />
      <Mapas mapas={relatorio.mapas} />
      <Numeros titulo="Números principais" nota={nota} numeros={relatorio.numeros} />
    </>
  );
}
