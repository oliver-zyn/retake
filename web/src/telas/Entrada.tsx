import { useRef, useState, type SyntheticEvent } from 'react';
import { Botao } from '../componentes/Botao';
import { Plano } from '../componentes/Plano';
import { Logo } from '../componentes/Topo';
import type { Conta, Painel } from '../dados';
import { lerConta } from '../conta';
import { Link } from '../rota';
import estilo from './Entrada.module.css';

interface Props {
  conta: Conta | null;
  /** Conta que a busca não achou, quando se chega aqui por causa disso. */
  naoEncontrada: Conta | null;
  apagou: boolean;
  /** Há um envio ou um pedido de apagar em andamento. */
  ocupado: boolean;
  aoAnalisar: (conta: Conta) => Promise<Painel>;
  aoComecar: () => void;
}

export function Entrada({ conta, naoEncontrada, apagou, ocupado, aoAnalisar, aoComecar }: Props) {
  const [nick, setNick] = useState(naoEncontrada ?? conta ?? '');
  const [aceite, setAceite] = useState(naoEncontrada !== null);
  const [semConta, setSemConta] = useState(naoEncontrada);
  const [erroDoNick, setErroDoNick] = useState(naoEncontrada ? NAO_ACHOU : null);
  const [erroDoAceite, setErroDoAceite] = useState(false);
  const [envio, setEnvio] = useState<'parado' | 'enviando' | 'falhou'>('parado');
  const campoNick = useRef<HTMLInputElement>(null);
  const campoAceite = useRef<HTMLInputElement>(null);

  async function enviar(evento: SyntheticEvent) {
    evento.preventDefault();
    if (ocupado) return;
    const lida = lerConta(nick);
    setErroDoNick('erro' in lida ? lida.erro : null);
    setErroDoAceite(!aceite);
    if ('erro' in lida) return campoNick.current?.focus();
    if (!aceite) return campoAceite.current?.focus();

    setEnvio('enviando');
    try {
      const { consulta } = await aoAnalisar(lida.conta);
      setEnvio('parado');
      if (consulta.situacao !== 'naoEncontrado') return aoComecar();
      setSemConta(lida.conta);
      setErroDoNick(NAO_ACHOU);
      campoNick.current?.focus();
    } catch {
      setEnvio('falhou');
    }
  }

  return (
    <div className={estilo.entrada}>
      <div className={estilo.chamada}>
        <Logo />
        <div>
          <h1>{semConta ? 'Esse nick não existe' : 'O que consertar primeiro'}</h1>
          <p className="lead">
            {semConta
              ? `A Riot não tem ninguém com o nick ${semConta}. Quase sempre é a tag: ela fica depois do # e aparece no seu perfil, dentro do jogo. Se você trocou de nick há pouco, use o novo.`
              : 'O Retake lê suas últimas 200 ranked, acha o que mais te custa round e mostra a prova.'}
          </p>
          {apagou && (
            <p className={estilo.aviso} role="status">
              Dados apagados. O Retake não guarda mais nada seu.
            </p>
          )}
          {conta && !semConta && (
            <p className={estilo.aviso}>
              <Link href="/relatorio">Abrir o relatório de {conta}</Link>
            </p>
          )}
        </div>
      </div>
      <Plano corte="emCima" entra={!semConta} className={estilo.plano}>
        <form onSubmit={evento => void enviar(evento)} noValidate>
          <label htmlFor="nick">Seu nick e tag</label>
          <input
            ref={campoNick}
            id="nick"
            type="text"
            value={nick}
            onChange={evento => setNick(evento.target.value)}
            placeholder="nick#tag"
            autoComplete="off"
            autoCapitalize="off"
            spellCheck={false}
            required
            aria-invalid={erroDoNick !== null}
            aria-describedby="erro-nick dica-nick"
          />
          <Erro id="erro-nick">{erroDoNick}</Erro>
          <p id="dica-nick" className={estilo.dica}>
            Como aparece no jogo.
          </p>
          <label className={estilo.aceite}>
            <input
              ref={campoAceite}
              type="checkbox"
              checked={aceite}
              onChange={evento => setAceite(evento.target.checked)}
              required
              aria-invalid={erroDoAceite}
              aria-describedby="erro-aceite"
            />
            <span>
              Este nick é meu e autorizo o Retake a buscar e guardar minhas partidas ranked. Posso apagar tudo quando
              quiser.
            </span>
          </label>
          <Erro id="erro-aceite">
            {erroDoAceite && 'Marque a autorização para continuar. Sem ela, o Retake não busca nada.'}
          </Erro>
          <Botao type="submit" tipo="sobreVermelho" largo disabled={ocupado}>
            {envio === 'enviando' ? 'Procurando…' : semConta ? 'Buscar de novo' : 'Analisar minhas partidas'}
          </Botao>
          <Erro id="erro-envio">
            {envio === 'falhou' && 'O Retake não respondeu. Espere um pouco e tente de novo.'}
          </Erro>
        </form>
      </Plano>
    </div>
  );
}

const NAO_ACHOU = 'Nenhuma conta com esse nick e tag.';

/** O alerta fica sempre na página: leitor de tela só anuncia o que muda dentro dele. */
function Erro({ id, children }: { id: string; children: string | false | null }) {
  return (
    <div id={id} role="alert">
      {children && <p className={estilo.erro}>{children}</p>}
    </div>
  );
}
