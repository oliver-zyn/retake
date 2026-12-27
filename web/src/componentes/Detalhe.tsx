import { useEffect, useId, useRef, useState } from 'react';
import { createPortal } from 'react-dom';
import estilo from './Detalhe.module.css';

interface Props {
  /** O que abre, dito também no alto do painel. */
  titulo: string;
  detalhe: React.ReactNode;
  children: React.ReactNode;
  className?: string | undefined;
  /** O ponto que este botão abre: é para cá que o foco volta quando se sai da prova dele. */
  ponto?: string;
}

/** O que está na tela abre o resto num painel: ao lado no computador, embaixo no celular. */
export function Abre({ titulo, detalhe, children, className = '', ponto }: Props) {
  const [aberto, setAberto] = useState(false);
  return (
    <>
      <button
        type="button"
        className={`${estilo.abre} ${className}`}
        aria-haspopup="dialog"
        data-ponto={ponto}
        onClick={() => setAberto(true)}
      >
        {children}
      </button>
      {/* Fora de onde o botão está: dentro de um título, o painel faria parte do nome dele. */}
      {aberto &&
        createPortal(
          <Painel titulo={titulo} aoFechar={() => setAberto(false)}>
            {detalhe}
          </Painel>,
          document.body,
        )}
    </>
  );
}

function Painel({ titulo, aoFechar, children }: { titulo: string; aoFechar: () => void; children: React.ReactNode }) {
  const id = useId();
  const painel = useRef<HTMLDialogElement>(null);
  useEffect(() => {
    if (!painel.current?.open) painel.current?.showModal();
  }, []);

  return (
    // O Esc e o botão já fecham pelo teclado: o clique é só o de fora do painel.
    // oxlint-disable-next-line jsx-a11y/click-events-have-key-events, jsx-a11y/no-noninteractive-element-interactions
    <dialog
      ref={painel}
      className={`branca ${estilo.painel}`}
      aria-labelledby={id}
      onClose={aoFechar}
      onClick={evento => evento.target === evento.currentTarget && painel.current?.close()}
    >
      <div className={estilo.dentro}>
        <button type="button" className={estilo.fechar} onClick={() => painel.current?.close()}>
          Fechar
        </button>
        <h2 id={id}>{titulo}</h2>
        {children}
      </div>
    </dialog>
  );
}
