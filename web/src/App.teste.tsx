import { act, render, screen, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { App } from './App';
import { Recusada, type Consulta, type Evolucao, type Fonte, type Painel, type Relatorio } from './dados';
import { abrir, emDia } from './dados/exemplos/estados';
import { bateu, evolucao, naoBateu, recemAssumida } from './dados/exemplos/evolucao';
import { completo, manter, poucas, primeiraDaSessao, semDefeito } from './dados/exemplos/relatorio';

const pronta = (relatorio: Relatorio): Consulta => ({ situacao: 'pronta', relatorio, atualizacao: emDia });

function fonteCom(inicial: Consulta, { conta = 'Exemplo#0000' as string | null, meta = null as Evolucao | null } = {}) {
  let painel: Painel = { consulta: inicial, meta };
  return {
    responder(consulta: Consulta) {
      painel = { ...painel, consulta };
    },
    contaSalva: vi.fn<Fonte['contaSalva']>(() => conta),
    buscaLigada: vi.fn<Fonte['buscaLigada']>(async () => true),
    analisar: vi.fn<Fonte['analisar']>(async () => painel),
    consultar: vi.fn<Fonte['consultar']>(async () => painel),
    atualizar: vi.fn<Fonte['atualizar']>(async () => painel),
    assumirMeta: vi.fn<Fonte['assumirMeta']>(async () => evolucao),
    desfazerMeta: vi.fn<Fonte['desfazerMeta']>(async () => {}),
    apagarTudo: vi.fn<Fonte['apagarTudo']>(async () => {}),
  };
}

async function abrirEm(caminho: string, fonte: Fonte) {
  history.replaceState(null, '', caminho);
  render(<App fonte={fonte} />);
  await act(async () => {});
}

const titulos = () => screen.getAllByRole('heading').map(h => h.textContent?.trim());

describe('entrada', () => {
  const semConta = () => fonteCom(pronta(completo), { conta: null });
  const campo = () => screen.getByLabelText('Seu nick e tag');
  const enviar = () => userEvent.click(screen.getByRole('button', { name: 'Analisar minhas partidas' }));

  it('sem conta, qualquer tela leva para a entrada', async () => {
    await abrirEm('/relatorio', semConta());
    expect(campo()).toBeVisible();
    expect(location.pathname).toBe('/');
  });

  it('vazia, mostra os dois erros, leva o foco ao nick e não busca nada', async () => {
    const fonte = semConta();
    await abrirEm('/', fonte);
    await enviar();
    expect(screen.getByText(/Escreva o nick e a tag/)).toBeVisible();
    expect(screen.getByText(/Marque a autorização/)).toBeVisible();
    expect(campo()).toHaveFocus();
    expect(campo()).toBeInvalid();
    expect(fonte.analisar).not.toHaveBeenCalled();
  });

  it('sem o consentimento não busca nada', async () => {
    const fonte = semConta();
    await abrirEm('/', fonte);
    await userEvent.type(campo(), 'Exemplo#0000');
    await enviar();
    expect(screen.getByRole('checkbox')).toHaveFocus();
    expect(fonte.analisar).not.toHaveBeenCalled();
  });

  it('com nick e consentimento, abre o relatório', async () => {
    const fonte = semConta();
    await abrirEm('/', fonte);
    await userEvent.type(campo(), ' Exemplo#0000{Tab} ');
    await enviar();
    expect(fonte.analisar).toHaveBeenCalledExactlyOnceWith('Exemplo#0000');
    expect(location.pathname).toBe('/relatorio');
    expect(screen.getByRole('heading', { level: 1 })).toHaveTextContent('Aqueça antes da primeira');
  });

  it('dois envios seguidos fazem uma busca só', async () => {
    const fonte = semConta();
    let soltar: (painel: Painel) => void = () => {};
    fonte.analisar.mockImplementation(() => new Promise(resolver => (soltar = resolver)));
    await abrirEm('/', fonte);
    await userEvent.type(campo(), 'Exemplo#0000');
    await userEvent.click(screen.getByRole('checkbox'));
    await userEvent.type(campo(), '{Enter}{Enter}');
    expect(screen.getByRole('button', { name: 'Procurando…' })).toBeDisabled();
    expect(fonte.analisar).toHaveBeenCalledTimes(1);
    await act(async () => soltar({ consulta: pronta(completo), meta: null }));
    expect(location.pathname).toBe('/relatorio');
  });

  it('nick que não existe mantém o que foi escrito e explica', async () => {
    const fonte = semConta();
    fonte.responder({ situacao: 'naoEncontrado' });
    await abrirEm('/', fonte);
    await userEvent.type(campo(), 'Exemplo#9999');
    await userEvent.click(screen.getByRole('checkbox'));
    await enviar();
    expect(screen.getByRole('heading', { level: 1 })).toHaveTextContent('Esse nick não existe');
    expect(screen.getByText('Nenhuma conta com esse nick e tag.')).toBeVisible();
    expect(campo()).toHaveValue('Exemplo#9999');
    expect(campo()).toHaveFocus();
    expect(location.pathname).toBe('/');
  });

  it('sem resposta, avisa e deixa tentar de novo', async () => {
    const fonte = semConta();
    fonte.analisar.mockRejectedValueOnce(new Error('rede'));
    await abrirEm('/', fonte);
    await userEvent.type(campo(), 'Exemplo#0000');
    await userEvent.click(screen.getByRole('checkbox'));
    await enviar();
    expect(screen.getByText(/O Retake não respondeu/)).toBeVisible();
    await enviar();
    expect(location.pathname).toBe('/relatorio');
  });

  it('recusa do servidor aparece com a mensagem dele, que diz quando tentar', async () => {
    const fonte = semConta();
    fonte.analisar.mockRejectedValueOnce(
      new Recusada('filaCheia', 'Tem gente demais na fila. Tente daqui a 2 minutos.'),
    );
    await abrirEm('/', fonte);
    await userEvent.type(campo(), 'Exemplo#0000');
    await userEvent.click(screen.getByRole('checkbox'));
    await enviar();
    expect(screen.getByText('Tem gente demais na fila. Tente daqui a 2 minutos.')).toBeVisible();
    expect(screen.queryByText(/O Retake não respondeu/)).not.toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'Analisar minhas partidas' })).toBeEnabled();
  });

  it('sem a chave no servidor, diz que a busca está desligada', async () => {
    const fonte = semConta();
    fonte.buscaLigada.mockResolvedValue(false);
    await abrirEm('/', fonte);
    expect(screen.getByText(/A busca de partidas está desligada/)).toBeVisible();
  });

  it('dados que o servidor não tem mais levam para a entrada, com o nick e o motivo', async () => {
    const fonte = fonteCom(pronta(completo));
    fonte.consultar.mockRejectedValue(new Recusada('semAutorizacao', 'O Retake não tem mais os dados desse nick.'));
    await abrirEm('/relatorio', fonte);
    expect(location.pathname).toBe('/');
    expect(screen.getByText('O Retake não tem mais os dados desse nick.')).toBeVisible();
    expect(campo()).toHaveValue('Exemplo#0000');
    expect(screen.getByRole('checkbox')).not.toBeChecked();
  });
});

describe('relatório', () => {
  it('o primeiro conselho é o título da página e os blocos seguem a ordem', async () => {
    await abrirEm('/relatorio', fonteCom(pronta(completo)));
    expect(titulos()[0]).toBe('Aqueça antes da primeira');
    expect(screen.getAllByRole('heading', { level: 2 }).map(h => h.textContent)).toEqual([
      'Depois disso',
      'Continue fazendo',
      'Mapas',
      'Mira por arma',
      'Números principais',
    ]);
  });

  it('não diz o que foi descartado', async () => {
    await abrirEm('/relatorio', fonteCom(pronta(completo)));
    expect(screen.queryByText(/Parecia defeito/)).not.toBeInTheDocument();
  });

  it('listas vazias não deixam bloco nem título solto', async () => {
    const { consulta } = await abrir('relatorio-vazio');
    await abrirEm('/relatorio', fonteCom(consulta));
    expect(titulos()).toEqual(['Aqueça antes da primeira']);
    expect(document.querySelector('figure, table, ul:empty')).toBeNull();
  });

  it('certeza baixa em primeiro lugar não vira ordem', async () => {
    const { consulta } = await abrir('relatorio-so-de-olho');
    await abrirEm('/relatorio', fonteCom(consulta));
    expect(screen.getByText('Fique de olho')).toBeVisible();
    expect(screen.queryByText('Conserte primeiro')).not.toBeInTheDocument();
  });

  it('sem nada a consertar, mostra os fortes, os mapas e a mira', async () => {
    await abrirEm('/relatorio', fonteCom(pronta(semDefeito)));
    expect(titulos()[0]).toBe('Nada a consertar');
    expect(titulos()).toEqual(expect.arrayContaining(['Continue fazendo', 'Mapas', 'Mira por arma']));
    expect(screen.queryByText('Conserte primeiro')).not.toBeInTheDocument();
  });

  it('com poucas partidas, mostra quanto falta e nenhum conselho', async () => {
    await abrirEm('/relatorio', fonteCom(pronta(poucas)));
    expect(titulos()[0]).toBe('Ainda não dá para dar conselho');
    expect(screen.getByText(/Faltam 76 partidas/)).toBeVisible();
    expect(screen.getByRole('progressbar')).toHaveAttribute('aria-valuenow', '24');
  });

  it('sem nenhuma partida, não fala em semana ruim nem em partidas guardadas', async () => {
    await abrirEm('/relatorio', fonteCom({ situacao: 'semRelatorio', partidas: 0, atualizacao: emDia }));
    expect(screen.getByText(/Não achamos nenhuma ranked/)).toBeVisible();
    expect(screen.queryByText(/semana ruim|ficam guardadas/)).not.toBeInTheDocument();
  });

  it('com menos de 20 partidas, só diz quanto falta', async () => {
    await abrirEm('/relatorio', fonteCom({ situacao: 'semRelatorio', partidas: 11, atualizacao: emDia }));
    expect(screen.getByText(/Faltam 89 partidas/)).toBeVisible();
    expect(screen.queryByRole('heading', { level: 2 })).not.toBeInTheDocument();
  });
});

describe('mapas e mira', () => {
  const secao = (nome: string) => within(screen.getByRole('region', { name: nome }));

  it('destaca o melhor e o pior com o número de partidas', async () => {
    await abrirEm('/relatorio', fonteCom(pronta(completo)));
    const mapas = secao('Mapas');
    expect(mapas.getAllByRole('heading', { level: 3 }).map(h => h.textContent)).toEqual(['Ascent', 'Sunset']);
    expect(mapas.getByText('em 26 partidas')).toBeVisible();
    expect(mapas.getByText('12 vitórias, 10 derrotas, 1 empate')).toBeInTheDocument();
  });

  it('sem melhor nem pior, fica só a lista e o motivo', async () => {
    await abrirEm('/relatorio', fonteCom(pronta(poucas)));
    const mapas = secao('Mapas');
    expect(mapas.queryByRole('heading', { level: 3 })).not.toBeInTheDocument();
    expect(mapas.getByText(/Ainda não dá para dizer/)).toBeVisible();
  });

  it('a barra de cada mapa é proporcional às partidas e ao placar', async () => {
    const lista = [
      { mapa: 'Ascent', vitorias: 6, derrotas: 3, empates: 1 },
      { mapa: 'Sunset', vitorias: 1, derrotas: 4, empates: 0 },
    ];
    await abrirEm('/relatorio', fonteCom(pronta({ ...completo, mapas: { lista, melhor: null, pior: null } })));
    const barras = secao('Mapas')
      .getAllByRole('listitem')
      .map(li => li.querySelector<HTMLElement>('.barra'));
    expect(barras.map(b => b?.style.width)).toEqual(['100%', '50%']);
    expect(
      barras.map(b => [...(b?.children ?? [])].map(i => [i.className, (i as HTMLElement).style.flexGrow])),
    ).toEqual([
      [
        ['vitorias', '6'],
        ['derrotas', '3'],
        ['empates', '1'],
      ],
      [
        ['vitorias', '1'],
        ['derrotas', '4'],
      ],
    ]);
  });

  it('compara cada arma com a média e diz a amostra', async () => {
    await abrirEm('/relatorio', fonteCom(pronta(completo)));
    const phantom = within(
      secao('Mira por arma').getByText('1.746 tiros', { selector: 'small' }).closest('li') as HTMLElement,
    );
    expect(phantom.getByText('20,1%')).toBeVisible();
    expect(phantom.getByText('23,8%')).toBeVisible();
    expect(phantom.getByRole('img', { name: 'contra' })).toBeInTheDocument();
  });
});

describe('prova de um ponto', () => {
  it('mostra gráfico com tabela, tentativas, causa, treino e meta', async () => {
    await abrirEm('/ponto/primeira-da-sessao', fonteCom(pronta(completo)));
    expect(titulos()).toEqual([
      'Aqueça antes da primeira',
      'Tentamos derrubar',
      'Causa provável',
      '15 min de DM',
      'Saldo acima de +2',
    ]);
    expect(screen.getByRole('row', { name: '1ª +0,4 de −1,2 a +1,9 58', hidden: true })).toBeInTheDocument();
  });

  it('as setas leem o gráfico coluna por coluna e Esc fecha', async () => {
    await abrirEm('/ponto/primeira-da-sessao', fonteCom(pronta(completo)));
    const grafico = screen.getByRole('group', { name: /Saldo por partida da sessão/ });
    act(() => grafico.focus());
    await userEvent.keyboard('{Home}{ArrowRight}');
    expect(screen.getByText('margem de +1,8 a +5,3')).toBeVisible();
    await userEvent.keyboard('{Escape}');
    expect(screen.queryByText('margem de +1,8 a +5,3')).not.toBeInTheDocument();
  });

  it('sem gráfico, mostra a comparação em número; sem causa, treino e meta, nada sobra', async () => {
    await abrirEm('/ponto/pos-plant', fonteCom(pronta(completo)));
    expect(screen.getByText('61,5%')).toBeVisible();
    expect(screen.getByText(/de −6,1 a \+0,8/)).toBeVisible();
    expect(titulos()).toEqual(['Pós-plant: fique de olho', 'Tentamos derrubar']);
  });

  it('gráfico sem barras vale o mesmo que sem gráfico', async () => {
    const grafico = { titulo: 'Vazio', legenda: 'Vazio', unidade: 'saldo' as const, barras: [] };
    const relatorio = { ...completo, consertar: [{ ...primeiraDaSessao, apoio: [], grafico }] };
    await abrirEm('/ponto/primeira-da-sessao', fonteCom(pronta(relatorio)));
    const prova = within(screen.getByRole('region', { name: 'A prova' }));
    expect(prova.getByText('+0,4')).toBeVisible();
    expect(prova.getByText('+3,0')).toBeVisible();
    expect(prova.queryByRole('figure')).not.toBeInTheDocument();
  });

  it('mostra a linha da meta e os números de apoio', async () => {
    await abrirEm('/ponto/primeira-da-sessao', fonteCom(pronta(completo)));
    const prova = within(screen.getByRole('region', { name: 'A prova' }));
    expect(prova.getByText('meta +2')).toBeVisible();
    expect(prova.getByText('46,6%')).toBeVisible();
    expect(prova.getByText('54,1%')).toBeVisible();
    expect(prova.getByText(/27 de 58 na primeira/)).toBeVisible();
  });

  it('diz por que a certeza não é maior e o que não resistiu', async () => {
    await abrirEm('/ponto/agente-yoru', fonteCom(pronta(completo)));
    expect(screen.getByText(/o pior de 7 sempre parece ruim/)).toBeVisible();
    const tentativas = within(screen.getByRole('region', { name: 'Tentamos derrubar' })).getAllByRole('listitem');
    expect(tentativas.map(li => li.textContent?.split('.')[0])).toEqual(['Resistiu', 'Resistiu', 'Não resistiu']);
  });

  it('assumir outra meta avisa qual ela troca', async () => {
    await abrirEm('/ponto/agente-yoru', fonteCom(pronta(completo), { meta: evolucao }));
    expect(screen.getByText('Troca a meta atual, “Aqueça antes da primeira”. É uma por vez.')).toBeVisible();
  });

  it('todo ponto do relatório abre', async () => {
    const fonte = fonteCom(pronta(completo));
    await abrirEm('/relatorio', fonte);
    const provas = screen.getAllByRole('link', { name: /Ver a prova/ }).map(a => a.getAttribute('href'));
    expect(provas).toEqual([...completo.consertar, ...manter].map(p => `/ponto/${p.id}`));
  });

  it('ponto que saiu do relatório tem uma saída', async () => {
    await abrirEm('/ponto/antigo', fonteCom(pronta(completo)));
    expect(titulos()).toEqual(['Esse ponto saiu do relatório']);
    expect(screen.getByRole('link', { name: 'Voltar ao relatório' })).toHaveAttribute('href', '/relatorio');
  });

  it('assumir e desfazer a meta mantêm o foco no lugar', async () => {
    const fonte = fonteCom(pronta(completo));
    await abrirEm('/ponto/primeira-da-sessao', fonte);
    await userEvent.click(screen.getByRole('button', { name: 'Assumir a meta' }));
    expect(fonte.assumirMeta).toHaveBeenCalledExactlyOnceWith('primeira-da-sessao');
    expect(screen.getByRole('link', { name: 'Acompanhar em Evolução' })).toHaveFocus();
    await userEvent.click(screen.getByRole('button', { name: 'Desfazer' }));
    expect(screen.getByRole('button', { name: 'Assumir a meta' })).toHaveFocus();
  });

  it('se a meta não foi salva, diz e deixa tentar', async () => {
    const fonte = fonteCom(pronta(completo));
    fonte.assumirMeta.mockRejectedValueOnce(new Error('rede'));
    await abrirEm('/ponto/primeira-da-sessao', fonte);
    await userEvent.click(screen.getByRole('button', { name: 'Assumir a meta' }));
    expect(screen.getByText('Não deu para salvar. Tente de novo.')).toBeVisible();
    await userEvent.click(screen.getByRole('button', { name: 'Assumir a meta' }));
    expect(screen.getByText('Meta assumida.')).toBeVisible();
  });
});

describe('evolução', () => {
  it('sem meta, manda para o primeiro ponto', async () => {
    await abrirEm('/evolucao', fonteCom(pronta(completo)));
    expect(screen.getByRole('link', { name: 'Ver o primeiro ponto' })).toHaveAttribute(
      'href',
      '/ponto/primeira-da-sessao',
    );
  });

  it('mostra a média, quanto falta e cada medida em texto', async () => {
    await abrirEm('/evolucao', fonteCom(pronta(completo), { meta: evolucao }));
    expect(screen.getByText('8/20')).toBeVisible();
    expect(screen.getByText(/faltam 12 para o veredito/)).toBeVisible();
    expect(screen.getAllByRole('row', { hidden: true })).toHaveLength(
      1 + evolucao.antes.length + evolucao.depois.length,
    );
  });

  it.each([
    ['meta-bateu', 'Meta batida'],
    ['meta-nao-bateu', 'Meta não batida'],
  ])('%s dá o veredito', async (estado, texto) => {
    const { consulta, meta } = await abrir(estado);
    await abrirEm('/evolucao', fonteCom(consulta, { meta }));
    expect(screen.getByText(texto)).toBeVisible();
    expect(screen.queryByText(/veredito/)).not.toBeInTheDocument();
  });

  it('meta sem nenhuma medida não mostra média nem gráfico', async () => {
    const { consulta, meta } = await abrir('meta-nova');
    await abrirEm('/evolucao', fonteCom(consulta, { meta }));
    expect(screen.getByText('0/20')).toBeVisible();
    expect(screen.queryByText(/média com a meta/)).not.toBeInTheDocument();
    expect(document.querySelector('figure')).toBeNull();
  });

  it('meta de um ponto que já saiu do relatório continua aberta e diz o que mede', async () => {
    await abrirEm('/evolucao', fonteCom(pronta(semDefeito), { meta: evolucao }));
    expect(titulos()).toEqual(['Aqueça antes da primeira']);
    expect(screen.getByText('8/20')).toBeVisible();
    expect(screen.getByText(/^primeiras partidas da sessão; faltam 12/)).toBeVisible();
    expect(screen.getByText('Saldo da primeira da sessão')).toBeVisible();
  });
});

describe('recomeçar a contagem', () => {
  const botao = () => screen.queryByRole('button', { name: 'Recomeçar a contagem' });
  const clicar = () => userEvent.click(screen.getByRole('button', { name: 'Recomeçar a contagem' }));
  const fechada = (meta: Evolucao) => {
    const fonte = fonteCom(pronta(completo), { meta });
    fonte.assumirMeta.mockResolvedValue(recemAssumida(primeiraDaSessao));
    return fonte;
  };

  it.each([
    ['batida', bateu],
    ['não batida', naoBateu],
  ])('na evolução, com a meta %s, começa outra e diz que a anterior é substituída', async (_, meta) => {
    const fonte = fechada(meta);
    await abrirEm('/evolucao', fonte);
    expect(screen.getByText(/substitui a contagem anterior/)).toBeVisible();
    await clicar();
    expect(fonte.assumirMeta).toHaveBeenCalledExactlyOnceWith('primeira-da-sessao');
    expect(screen.getByText('0/20')).toBeVisible();
    expect(screen.getByText(/^Meta assumida/)).toHaveFocus();
    expect(botao()).toBeNull();
  });

  it('na página do ponto, mostra o veredito e recomeça sem perder o foco', async () => {
    const fonte = fechada(naoBateu);
    await abrirEm('/ponto/primeira-da-sessao', fonte);
    expect(screen.getByText('Meta não batida.')).toBeVisible();
    expect(screen.getByText(/substitui a contagem anterior/)).toBeVisible();
    await clicar();
    expect(fonte.assumirMeta).toHaveBeenCalledExactlyOnceWith('primeira-da-sessao');
    expect(screen.getByText('Meta assumida.')).toBeVisible();
    expect(screen.getByRole('link', { name: 'Acompanhar em Evolução' })).toHaveFocus();
    expect(botao()).toBeNull();
  });

  it.each(['/evolucao', '/ponto/primeira-da-sessao'])('em %s, se falhar, diz e deixa tentar', async caminho => {
    const fonte = fechada(bateu);
    fonte.assumirMeta.mockRejectedValueOnce(new Error('rede'));
    await abrirEm(caminho, fonte);
    await clicar();
    expect(screen.getByText('Não deu para recomeçar. Tente de novo.')).toBeVisible();
    await clicar();
    expect(botao()).toBeNull();
  });

  it.each(['/evolucao', '/ponto/primeira-da-sessao'])('em %s, com a janela aberta, não aparece', async caminho => {
    await abrirEm(caminho, fechada(evolucao));
    expect(screen.getAllByRole('heading').length).toBeGreaterThan(0);
    expect(botao()).toBeNull();
  });

  it('com o ponto fora do relatório, fica só o veredito', async () => {
    await abrirEm('/evolucao', fonteCom(pronta(semDefeito), { meta: bateu }));
    expect(screen.getByText('Meta batida')).toBeVisible();
    expect(botao()).toBeNull();
  });
});

describe('busca e falhas', () => {
  beforeEach(() => {
    vi.useFakeTimers({ shouldAdvanceTime: true });
    return () => vi.useRealTimers();
  });

  const buscando = (baixadas: number, parcial: Relatorio | null = null): Consulta => ({
    situacao: 'buscando',
    progresso: { baixadas, limite: 200, segundosPorPartida: 3, parcial },
  });
  const passar = (ms: number) => act(() => vi.advanceTimersByTimeAsync(ms));

  it('acompanha a busca até o relatório ficar pronto', async () => {
    const fonte = fonteCom(buscando(64));
    await abrirEm('/relatorio', fonte);
    expect(titulos()[0]).toBe('Faltam 36 partidas para os conselhos');
    fonte.responder(buscando(99));
    await passar(3000);
    expect(titulos()[0]).toBe('Falta 1 partida para os conselhos');
    fonte.responder(pronta(completo));
    await passar(3000);
    expect(titulos()[0]).toBe('Aqueça antes da primeira');
    const chamadas = fonte.consultar.mock.calls.length;
    await passar(20_000);
    expect(fonte.consultar).toHaveBeenCalledTimes(chamadas);
  });

  it('continua buscando depois de uma consulta sem resposta', async () => {
    const fonte = fonteCom(buscando(64));
    await abrirEm('/relatorio', fonte);
    fonte.consultar.mockRejectedValueOnce(new Error('rede'));
    await passar(3000);
    expect(screen.getByText(/O Retake não respondeu agora/)).toBeVisible();
    fonte.responder(buscando(70));
    await passar(3000);
    expect(titulos()[0]).toBe('Faltam 30 partidas para os conselhos');
    expect(screen.queryByText(/O Retake não respondeu agora/)).not.toBeInTheDocument();
  });

  it('com 100 partidas, abre o relatório parcial e volta para a busca', async () => {
    await abrirEm('/relatorio', fonteCom(buscando(120, completo)));
    const clicar = userEvent.setup({ advanceTimers: vi.advanceTimersByTime });
    await clicar.click(screen.getByRole('button', { name: 'Abrir com 180 partidas' }));
    expect(titulos()[0]).toBe('Aqueça antes da primeira');
    expect(screen.getByText(/A busca continua: 120 de 200/)).toBeVisible();
    await clicar.click(screen.getByRole('button', { name: 'Ver a busca' }));
    expect(titulos()[0]).toBe('Já dá para montar os conselhos');
  });

  it('com a API fora, tenta sozinho em 45 s e abre o relatório salvo', async () => {
    vi.setSystemTime('2026-12-20T22:00:00-03:00');
    const fora: Consulta = {
      situacao: 'foraDoAr',
      desde: '2026-12-20T21:40:00-03:00',
      salvo: { em: new Date(Date.now() - 86_400_000).toISOString(), relatorio: completo },
    };
    const fonte = fonteCom(fora);
    await abrirEm('/relatorio', fonte);
    expect(screen.getByText(/não responde desde as 21:40/)).toBeVisible();
    const antes = fonte.consultar.mock.calls.length;
    for (let s = 0; s < 45; s++) await passar(1000);
    expect(fonte.consultar).toHaveBeenCalledTimes(antes + 1);
    expect(screen.getByText('Tentamos agora: ainda sem resposta.')).toBeVisible();
    const clicar = userEvent.setup({ advanceTimers: vi.advanceTimersByTime });
    await clicar.click(screen.getByRole('button', { name: 'Abrir o relatório de ontem' }));
    expect(titulos()[0]).toBe('Aqueça antes da primeira');
    expect(screen.getByText(/Relatório salvo/)).toBeVisible();
  });

  it('com o relatório salvo aberto, continua tentando até a fonte voltar', async () => {
    const agora = new Date().toISOString();
    const fonte = fonteCom({ situacao: 'foraDoAr', desde: agora, salvo: { em: agora, relatorio: poucas } });
    await abrirEm('/relatorio', fonte);
    const clicar = userEvent.setup({ advanceTimers: vi.advanceTimersByTime });
    await clicar.click(screen.getByRole('button', { name: 'Abrir o relatório de hoje' }));
    expect(screen.getByText('Relatório salvo de hoje. A fonte das partidas segue fora do ar.')).toBeVisible();
    expect(screen.queryByRole('button', { name: 'Buscar partidas novas' })).not.toBeInTheDocument();

    fonte.responder(pronta(poucas));
    await passar(45_000);
    expect(screen.queryByText(/segue fora do ar/)).not.toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'Buscar partidas novas' })).toBeEnabled();
  });

  it.each([
    ['relatório', completo, '180 partidas'],
    ['poucas partidas', poucas, '24 partidas'],
  ])('com %s, busca partidas novas e diz quando acabou', async (_, relatorio, quantas) => {
    const fonte = fonteCom(pronta(relatorio));
    await abrirEm('/relatorio', fonte);
    expect(screen.getByText(/^Partidas buscadas /)).toBeVisible();
    const andando = { situacao: 'pronta' as const, relatorio, atualizacao: { ...emDia, emAndamento: true } };
    fonte.responder(andando);
    const clicar = userEvent.setup({ advanceTimers: vi.advanceTimersByTime });
    const botao = screen.getByRole('button', { name: 'Buscar partidas novas' });
    await clicar.click(botao);
    await passar(0);
    expect(fonte.atualizar).toHaveBeenCalledTimes(1);
    expect(screen.getByText('Buscando partidas novas…')).toBeVisible();
    expect(botao).toBeDisabled();

    fonte.responder({ ...andando, atualizacao: { ...emDia, em: new Date().toISOString() } });
    // A espera de 2 s só começa a contar depois que a tela termina de se atualizar.
    await passar(0);
    await passar(2000);
    expect(screen.getByText(`Busca feita: ${quantas} no histórico.`)).toBeVisible();
    expect(botao).toBeEnabled();
  });

  it('pedir partidas novas cedo demais mostra quanto falta', async () => {
    const fonte = fonteCom(pronta(completo));
    fonte.atualizar.mockRejectedValueOnce(new Recusada('atualizadoAgora', 'Dá para buscar de novo daqui a 3 minutos.'));
    await abrirEm('/relatorio', fonte);
    const clicar = userEvent.setup({ advanceTimers: vi.advanceTimersByTime });
    await clicar.click(screen.getByRole('button', { name: 'Buscar partidas novas' }));
    await passar(0);
    expect(screen.getByText('Dá para buscar de novo daqui a 3 minutos.')).toBeVisible();
    expect(titulos()[0]).toBe('Aqueça antes da primeira');
  });

  it('com a fonte fora, quem tem relatório vê o último com a data', async () => {
    vi.setSystemTime('2026-12-20T22:00:00-03:00');
    const atualizacao = { em: '2026-12-19T20:10:00-03:00', emAndamento: true, foraDesde: '2026-12-20T21:40:00-03:00' };
    await abrirEm('/relatorio', fonteCom({ situacao: 'pronta', relatorio: completo, atualizacao }));
    expect(titulos()[0]).toBe('Aqueça antes da primeira');
    expect(screen.getByText(/não responde desde as 21:40.*buscadas ontem, às 20:10/)).toBeVisible();
  });

  it('se o próprio Retake não responde, avisa e volta sozinho', async () => {
    const fonte = fonteCom(pronta(completo));
    fonte.consultar.mockRejectedValue(new Error('rede'));
    await abrirEm('/relatorio', fonte);
    expect(titulos()[0]).toBe('O Retake não respondeu');
    fonte.consultar.mockRejectedValue(new Recusada('buscaDesligada', 'A busca está desligada neste servidor.'));
    for (let s = 0; s < 45; s++) await passar(1000);
    expect(titulos()[0]).toBe('Agora não dá para abrir');
    expect(screen.getByText(/A busca está desligada neste servidor\./)).toBeVisible();
    fonte.consultar.mockResolvedValue({ consulta: pronta(completo), meta: null });
    for (let s = 0; s < 45; s++) await passar(1000);
    expect(titulos()[0]).toBe('Aqueça antes da primeira');
  });
});

describe('dados do jogador', () => {
  const apagar = async () => {
    await userEvent.click(screen.getByText('Apagar meus dados'));
    await userEvent.click(screen.getByRole('button', { name: 'Apagar tudo de Exemplo#0000' }));
  };

  it('apagar leva para a entrada vazia e confirma', async () => {
    const fonte = fonteCom(pronta(completo));
    await abrirEm('/relatorio', fonte);
    await apagar();
    expect(fonte.apagarTudo).toHaveBeenCalledTimes(1);
    expect(screen.getByText(/Dados apagados/)).toBeVisible();
    expect(screen.getByLabelText('Seu nick e tag')).toHaveValue('');
    expect(screen.queryByText('Apagar meus dados')).not.toBeInTheDocument();
  });

  it('quem trocou de nick na Riot ainda consegue apagar', async () => {
    const fonte = fonteCom({ situacao: 'naoEncontrado' });
    await abrirEm('/relatorio', fonte);
    await apagar();
    expect(fonte.apagarTudo).toHaveBeenCalledTimes(1);
    expect(screen.getByText(/Dados apagados/)).toBeVisible();
  });

  it('não apaga no meio de um envio, que traria a conta de volta', async () => {
    const fonte = fonteCom(pronta(completo));
    let soltar: (painel: Painel) => void = () => {};
    fonte.analisar.mockImplementation(() => new Promise(resolver => (soltar = resolver)));
    await abrirEm('/', fonte);
    await userEvent.click(screen.getByRole('checkbox'));
    await userEvent.click(screen.getByRole('button', { name: 'Analisar minhas partidas' }));
    await apagar();
    expect(fonte.apagarTudo).not.toHaveBeenCalled();
    await act(async () => soltar({ consulta: pronta(completo), meta: null }));
    await userEvent.click(screen.getByRole('button', { name: 'Apagar tudo de Exemplo#0000' }));
    expect(screen.getByText(/Dados apagados/)).toBeVisible();
  });

  it('se não apagou, não diz que apagou', async () => {
    const fonte = fonteCom(pronta(completo));
    fonte.apagarTudo.mockRejectedValueOnce(new Error('rede'));
    await abrirEm('/relatorio', fonte);
    await apagar();
    expect(screen.getByText(/Não deu para apagar agora/)).toBeVisible();
    expect(screen.queryByText(/Dados apagados/)).not.toBeInTheDocument();
  });

  it.each(['/', '/relatorio', '/ponto/primeira-da-sessao', '/evolucao', '/nao-existe'])(
    'o aviso de não endosso está em %s',
    async caminho => {
      await abrirEm(caminho, fonteCom(pronta(completo)));
      expect(within(screen.getByRole('contentinfo')).getByText(/não é endossado pela Riot Games/)).toBeVisible();
    },
  );
});
