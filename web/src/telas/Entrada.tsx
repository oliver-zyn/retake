import { useEffect, useRef, useState, type SyntheticEvent } from 'react';
import { Botao } from '../componentes/Botao';
import { Plano } from '../componentes/Plano';
import { Logo } from '../componentes/Topo';
import { Recusada, type Conta, type Painel } from '../dados';
import { lerConta } from '../conta';
import { Link } from '../rota';
import estilo from './Entrada.module.css';

interface Props {
  conta: Conta | null;
  /** Conta que a busca não achou, quando se chega aqui por causa disso. */
  naoEncontrada: Conta | null;
  /** Conta de que o servidor não tem mais os dados, com o que ele disse. */
  perdida: { conta: Conta; mensagem: string } | null;
  buscaLigada: boolean;
  apagou: boolean;
  /** Há um envio ou um pedido de apagar em andamento. */
  ocupado: boolean;
  aoAnalisar: (conta: Conta) => Promise<Painel>;
  aoComecar: () => void;
}

export function Entrada(props: Props) {
  const { conta, naoEncontrada, perdida, buscaLigada, apagou, ocupado, aoAnalisar, aoComecar } = props;
  const [nick, setNick] = useState(naoEncontrada ?? conta ?? perdida?.conta ?? '');
  const [aceite, setAceite] = useState(naoEncontrada !== null);
  const [semConta, setSemConta] = useState(naoEncontrada);
  const [erroDoNick, setErroDoNick] = useState(naoEncontrada ? NAO_ACHOU : null);
  const [erroDoAceite, setErroDoAceite] = useState(false);
  const [enviando, setEnviando] = useState(false);
  const [erroDoEnvio, setErroDoEnvio] = useState<string | null>(null);
  const campoNick = useRef<HTMLInputElement>(null);
  const campoAceite = useRef<HTMLInputElement>(null);

  // A notícia chegou depois de a tela já ter ido para a busca: o foco que a troca deixou no conteúdo é do campo a corrigir.
  useEffect(() => {
    if (naoEncontrada && document.activeElement?.matches('main')) campoNick.current?.focus();
  }, [naoEncontrada]);

  async function enviar(evento: SyntheticEvent) {
    evento.preventDefault();
    if (ocupado) return;
    const lida = lerConta(nick);
    setErroDoNick('erro' in lida ? lida.erro : null);
    setErroDoAceite(!aceite);
    if ('erro' in lida) return campoNick.current?.focus();
    if (!aceite) return campoAceite.current?.focus();

    setErroDoEnvio(null);
    setEnviando(true);
    try {
      const { consulta } = await aoAnalisar(lida.conta);
      if (consulta.situacao !== 'naoEncontrado') return aoComecar();
      setSemConta(lida.conta);
      setErroDoNick(NAO_ACHOU);
      campoNick.current?.focus();
    } catch (erro) {
      setErroDoEnvio(
        erro instanceof Recusada ? erro.message : 'O Retake não respondeu. Espere um pouco e tente de novo.',
      );
    } finally {
      setEnviando(false);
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
          {perdida && !semConta && (
            <p className={estilo.aviso} role="status">
              {perdida.mensagem}
            </p>
          )}
          {!buscaLigada && (
            <p className={estilo.aviso} role="status">
              A busca de partidas está desligada neste servidor. Só dá para abrir relatório que já estava pronto.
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
            {enviando ? 'Procurando…' : semConta ? 'Buscar de novo' : 'Analisar minhas partidas'}
          </Botao>
          <Erro id="erro-envio">{erroDoEnvio}</Erro>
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
