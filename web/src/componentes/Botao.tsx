import type { ButtonHTMLAttributes } from 'react';
import { Link } from '../rota';
import estilo from './Botao.module.css';

/** principal: vermelho, um por tela. sobreVermelho: preto, dentro do plano. secundario: só o contorno. */
type Tipo = 'principal' | 'sobreVermelho' | 'secundario';

const classe = (tipo: Tipo, largo = false) => `${estilo.botao} ${estilo[tipo]} ${largo ? estilo.largo : ''}`;

interface Props extends ButtonHTMLAttributes<HTMLButtonElement> {
  tipo?: Tipo;
  largo?: boolean;
}

export function Botao({ tipo = 'principal', largo = false, type = 'button', ...resto }: Props) {
  // oxlint-disable-next-line react/button-has-type
  return <button type={type} className={classe(tipo, largo)} {...resto} />;
}

export function LinkBotao({ tipo = 'principal', href, children }: { tipo?: Tipo; href: string; children: string }) {
  return (
    <Link href={href} className={classe(tipo)}>
      {children}
    </Link>
  );
}
