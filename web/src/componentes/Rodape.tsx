import { useState } from 'react';
import type { Relatorio } from '../dados';
import { ComoContamosAsArmas } from './Armas';
import { temArte } from './arte';
import { Botao } from './Botao';
import { Abre } from './Detalhe';
import { COMO_CONTAMOS_OS_LUGARES } from './Lugares';
import estilo from './Rodape.module.css';

interface Props {
  conta: string | null;
  /** O que está aberto, para dizer como cada conta dele é feita. */
  relatorio: Relatorio | null;
  /** Há um envio ou um pedido de apagar em andamento. */
  ocupado: boolean;
  aoApagar: () => Promise<void>;
}

export function Rodape({ conta, relatorio, ocupado, aoApagar }: Props) {
  return (
    <footer className={`preta ${estilo.rodape}`}>
      <div className={estilo.links}>
        {relatorio && (
          <Abre titulo="Como contamos" detalhe={<ComoContamos relatorio={relatorio} />}>
            Como contamos
          </Abre>
        )}
        <Abre titulo="Créditos" detalhe={<Creditos />}>
          Créditos
        </Abre>
        {conta && (
          <Abre titulo="Apagar meus dados" detalhe={<ApagarDados {...{ conta, ocupado, aoApagar }} />}>
            Apagar meus dados
          </Abre>
        )}
      </div>
      <p>
        O Retake não é endossado pela Riot Games e não reflete as opiniões dela nem de quem produz ou administra as
        propriedades da Riot.
      </p>
      <p>
        O Retake foi criado sob a política “Legal Jibber Jabber” da Riot Games, com recursos que pertencem à Riot Games.
        A Riot Games não endossa nem patrocina este projeto.
      </p>
    </footer>
  );
}

function ComoContamos({ relatorio }: { relatorio: Relatorio }) {
  const { explicacoes, filtro, melhorArma, mira, lugares } = relatorio;
  return (
    <>
      {filtro.cortes.length > 0 && <p>{filtro.nota}</p>}
      <p>“Outros” é a média dos outros nove da partida.</p>
      {lugares.length > 0 && <p>{COMO_CONTAMOS_OS_LUGARES}</p>}
      <h3>Armas</h3>
      <ComoContamosAsArmas escolha={melhorArma} mira={mira} />
      {melhorArma.distancia && <p>{melhorArma.distancia.conta}</p>}
      <h3>O que cada palavra quer dizer</h3>
      {explicacoes.map(({ id, nome, oQueE, exemplo }) => (
        <p key={id}>
          <b>{nome}.</b> {oQueE} {exemplo}
        </p>
      ))}
    </>
  );
}

function Creditos() {
  return (
    <>
      {temArte && (
        <p>
          Retratos dos agentes e desenhos das armas: Public Content Catalog 08.09, o pacote oficial da{' '}
          <a href="https://developer.riotgames.com/docs/valorant">Riot Games</a>. O agente que ainda não está nele
          aparece como silhueta.
        </p>
      )}
      <p>
        Letra: Barlow, de The Barlow Project Authors, com a{' '}
        <a href="/licencas/OFL-barlow.txt">SIL Open Font License 1.1</a>.
      </p>
      <p>Riot Games e as propriedades associadas são marcas da Riot Games, Inc.</p>
    </>
  );
}

function ApagarDados({ conta, ocupado, aoApagar }: Pick<Props, 'ocupado' | 'aoApagar'> & { conta: string }) {
  const [falhou, setFalhou] = useState(false);

  async function apagar() {
    setFalhou(false);
    try {
      await aoApagar();
    } catch {
      setFalhou(true);
    }
  }

  return (
    <>
      <p>Apaga as partidas guardadas, o relatório e a sua autorização. Não tem volta.</p>
      <div className="acoes">
        <Botao tipo="secundario" disabled={ocupado} onClick={() => void apagar()}>
          Apagar tudo de {conta}
        </Botao>
        <p role="status">{falhou && 'Não deu para apagar agora. Tente de novo.'}</p>
      </div>
    </>
  );
}
