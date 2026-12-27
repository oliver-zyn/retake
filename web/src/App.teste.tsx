import { act, cleanup, render, screen, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { App } from './App';
import {
  Recusada,
  type Consulta,
  type Corte,
  type Fonte,
  type Painel,
  type PartidaDaSessao,
  type Ponto,
  type Relatorio,
} from './dados';
import { abrir, emDia, oitoPartidas, PARTIDAS } from './dados/exemplos/estados';
import { completo, dueloDePerto, manter, poucas, primeiraDaSessao, semDefeito } from './dados/exemplos/relatorio';
import { valor } from './formato';

const pronta = (relatorio: Relatorio): Consulta => ({ situacao: 'pronta', relatorio, atualizacao: emDia });

function fonteCom(inicial: Consulta, { conta = 'Exemplo#0000' as string | null } = {}) {
  let painel: Painel = { consulta: inicial };
  return {
    responder(consulta: Consulta) {
      painel = { consulta };
    },
    contaSalva: vi.fn<Fonte['contaSalva']>(() => conta),
    buscaLigada: vi.fn<Fonte['buscaLigada']>(async () => true),
    analisar: vi.fn<Fonte['analisar']>(async () => painel),
    consultar: vi.fn<Fonte['consultar']>(async () => painel),
    atualizar: vi.fn<Fonte['atualizar']>(async () => painel),
    apagarTudo: vi.fn<Fonte['apagarTudo']>(async () => {}),
  };
}

async function abrirEm(caminho: string, fonte: Fonte) {
  history.replaceState(null, '', caminho);
  render(<App fonte={fonte} />);
  await act(async () => {});
}

/** Abre um painel pelo que está escrito no botão e devolve o que há nele. */
async function abrirPainel(botao: string | RegExp, clicar = userEvent.click) {
  await clicar(screen.getByRole('button', { name: botao }));
  return within(screen.getByRole('dialog'));
}

const fechar = () => userEvent.click(screen.getByRole('button', { name: 'Fechar' }));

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
    await act(async () => soltar({ consulta: pronta(completo) }));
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
  it('o primeiro conselho é o título da página, com a última sessão ao lado, e os blocos seguem a ordem', async () => {
    await abrirEm('/relatorio', fonteCom(pronta(completo)));
    expect(titulos()[0]).toBe('Aqueça antes da primeira');
    expect(screen.getAllByRole('heading', { level: 2 }).map(h => h.textContent)).toEqual([
      'Última sessão 22/12',
      'Depois, olhe',
      'Continue assim',
      'Abyss, ataque: cuidado no A Main',
      'Corrode, defesa: cuidado no A Pocket',
      'Seus números',
      'Jogue de Vandal',
      'Mapas',
    ]);
  });

  it.each([
    ['nada a consertar', semDefeito, 'Continue assim', 'Jogue de Vandal'],
    ['poucas partidas', poucas, 'O que já aparece', 'Armas'],
  ])('com %s, a sessão continua no alto e o resto vem na mesma ordem', async (_, relatorio, fortes, armas) => {
    await abrirEm('/relatorio', fonteCom(pronta(relatorio)));
    expect(screen.getAllByRole('heading', { level: 2 }).map(h => h.textContent)).toEqual([
      'Última sessão 22/12',
      fortes,
      'Seus números',
      armas,
      'Mapas',
    ]);
    expect(screen.getByText(relatorio.resumo)).toBeVisible();
  });

  it('o primeiro ponto diz só o principal e o treino curto', async () => {
    await abrirEm('/relatorio', fonteCom(pronta(completo)));
    expect(screen.getByText(primeiraDaSessao.curta)).toBeVisible();
    expect(screen.getByText('15 minutos antes da ranked.').parentElement).toHaveTextContent(
      `15 minutos antes da ranked. ${primeiraDaSessao.treino?.curta}`,
    );
    for (const texto of [primeiraDaSessao.frase, primeiraDaSessao.efeito, completo.resumo])
      expect(screen.queryByText(texto)).not.toBeInTheDocument();
  });

  it('sem treino, o primeiro ponto não deixa o lugar dele', async () => {
    const { consulta } = await abrir('relatorio-so-de-olho');
    await abrirEm('/relatorio', fonteCom(consulta));
    expect(titulos()[0]).toBe('Pós-plant: fique de olho');
    expect(document.querySelector('.treino')).toBeNull();
  });

  it.each([...completo.consertar, ...completo.manter].map(p => [p.titulo, p] as const))(
    '%s abre com a frase inteira, o custo, o treino, a certeza e a prova',
    async (titulo, ponto) => {
      await abrirEm('/relatorio', fonteCom(pronta(completo)));
      const painel = await abrirPainel(titulo);
      for (const texto of [ponto.frase, ponto.efeito, ponto.porQueNaoMais, ponto.treino?.frase])
        if (texto) expect(painel.getByText(texto)).toBeVisible();
      expect(painel.getByRole('heading', { name: /^Certeza (alta|média|baixa)$/ })).toBeVisible();
      expect(painel.getByText(/Certeza alta passou em todos os testes/)).toBeVisible();
      expect(painel.getByRole('link', { name: 'Ver a prova' })).toHaveAttribute('href', `/ponto/${ponto.id}`);
    },
  );

  it('fechar um painel devolve o foco a quem abriu', async () => {
    await abrirEm('/relatorio', fonteCom(pronta(completo)));
    await abrirPainel('Joga junto');
    await fechar();
    expect(screen.queryByRole('dialog')).not.toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'Joga junto' })).toHaveFocus();
  });

  it('o clique fora do painel fecha, e dentro dele não', async () => {
    await abrirEm('/relatorio', fonteCom(pronta(completo)));
    const painel = await abrirPainel('Joga junto');
    await userEvent.click(painel.getByText(/Você trada 19,6%/));
    await userEvent.click(screen.getByRole('dialog'));
    expect(screen.queryByRole('dialog')).not.toBeInTheDocument();
  });

  it('ao voltar da prova, o foco vai para o ponto que a abriu', async () => {
    await abrirEm('/relatorio', fonteCom(pronta(completo)));
    const painel = await abrirPainel('Joga junto');
    await userEvent.click(painel.getByRole('link', { name: 'Ver a prova' }));
    expect(location.pathname).toBe('/ponto/joga-junto');
    expect(screen.queryByRole('dialog')).not.toBeInTheDocument();
    await userEvent.click(screen.getByRole('link', { name: 'Voltar ao relatório' }));
    expect(screen.getByRole('button', { name: 'Joga junto' })).toHaveFocus();
  });

  it('certeza baixa vai escrita ao lado do ponto, sem precisar abrir', async () => {
    await abrirEm('/relatorio', fonteCom(pronta(completo)));
    const baixas = [...completo.consertar, ...completo.manter].filter(p => p.certeza === 'baixa');
    expect(baixas).toHaveLength(1);
    expect(screen.getAllByText(/Ainda sem certeza\./)).toHaveLength(1);
    expect(screen.getByText(`${baixas[0]?.curta} Ainda sem certeza.`)).toBeVisible();
  });

  it('não diz o que foi descartado', async () => {
    await abrirEm('/relatorio', fonteCom(pronta(completo)));
    expect(screen.queryByText(/Parecia defeito/)).not.toBeInTheDocument();
  });

  it('listas vazias não deixam bloco nem título solto', async () => {
    const { consulta } = await abrir('relatorio-vazio');
    await abrirEm('/relatorio', fonteCom(consulta));
    expect(titulos()).toEqual(['Aqueça antes da primeira', 'Última sessão 22/12', 'Armas']);
    expect(document.querySelector('figure, ul:empty, ol:empty')).toBeNull();
  });

  it('cada lugar avisa onde é, mostra o mapa descrito e abre com o resto', async () => {
    await abrirEm('/relatorio', fonteCom(pronta(completo)));
    for (const { titulo, chamada, curta, frase, rever, porQueNaoMais, desenho } of completo.lugares) {
      const secao = within(screen.getByRole('region', { name: titulo }));
      expect(secao.getByText(curta)).toBeVisible();
      const mapa = secao.getByRole('img', { name: desenho.descricao });
      expect(mapa).toHaveAttribute('viewBox', `0 0 ${desenho.largura} ${desenho.altura}`);
      expect(mapa.querySelector('.mortes')).toHaveAttribute('d', desenho.mortes);
      expect(within(mapa).getByText(desenho.lugar.nome)).toBeInTheDocument();
      const painel = await abrirPainel(chamada);
      for (const texto of [frase, rever, desenho.legenda, porQueNaoMais])
        if (texto) expect(painel.getByText(texto)).toBeVisible();
      expect(painel.getByRole('heading', { name: /^Certeza (alta|média)$/ })).toBeVisible();
      await fechar();
    }
  });

  it.each([
    ['com conselhos', completo],
    ['sem nada a consertar', semDefeito],
    ['com poucas partidas', poucas],
  ])('sem lugar fora do normal, não há seção nem aviso, %s', async (_, relatorio) => {
    await abrirEm('/relatorio', fonteCom(pronta({ ...relatorio, lugares: [] })));
    expect(screen.queryByRole('heading', { name: /cuidado/i })).not.toBeInTheDocument();
    const contamos = await abrirPainel('Como contamos');
    expect(contamos.queryByText(/fora do normal/i)).not.toBeInTheDocument();
  });

  it('sem nada a consertar mas com um lugar, a abertura não diz que não achou nada', async () => {
    const { consulta } = await abrir('nada-com-lugar');
    await abrirEm('/relatorio', fonteCom(consulta));
    expect(screen.getByRole('region', { name: 'A Main, no ataque da Abyss' })).toBeVisible();
    expect(screen.getByText(/O que vale rever é só o lugar do mapa/)).toBeVisible();
    expect(screen.queryByText(/nada se separou do acaso/)).not.toBeInTheDocument();
  });

  it('com dois lugares para rever, a abertura fala dos dois', async () => {
    const { consulta } = await abrir('nada-com-lugares');
    await abrirEm('/relatorio', fonteCom(consulta));
    expect(screen.getByText(/O que vale rever são só os lugares do mapa, mais abaixo\./)).toBeVisible();
  });

  it('certeza baixa em primeiro lugar não se passa por certa', async () => {
    const { consulta } = await abrir('relatorio-so-de-olho');
    await abrirEm('/relatorio', fonteCom(consulta));
    expect(screen.getByText('Você ganha 62%. Os outros, 64%. Ainda sem certeza.')).toBeVisible();
  });

  it('sem nada a consertar, diz que não é elogio e não mostra nada para olhar depois', async () => {
    await abrirEm('/relatorio', fonteCom(pronta(semDefeito)));
    expect(titulos()[0]).toBe('Nada a consertar');
    expect(screen.getByText(/Não é elogio/)).toBeVisible();
    expect(screen.queryByRole('heading', { name: 'Depois, olhe' })).not.toBeInTheDocument();
  });

  it('com poucas partidas, diz quantas jogar e não dá conselho', async () => {
    await abrirEm('/relatorio', fonteCom(pronta(poucas)));
    expect(titulos()[0]).toBe('Ainda não dá para dar conselho');
    expect(screen.getByText(/Jogue mais 76 e volte aqui; estas ficam guardadas/)).toBeVisible();
    expect(screen.getByRole('progressbar')).toHaveAttribute('aria-valuenow', '24');
  });

  it('sem nenhuma partida, não fala em semana ruim nem em partidas guardadas', async () => {
    await abrirEm('/relatorio', fonteCom({ situacao: 'semRelatorio', partidas: 0, atualizacao: emDia }));
    expect(screen.getByText(/Não achamos nenhuma ranked/)).toBeVisible();
    expect(screen.queryByText(/semana ruim|ficam guardadas/)).not.toBeInTheDocument();
  });

  it.each([
    [99, /Você tem 99 ranked.*Jogue mais 1 e volte aqui; estas ficam guardadas/],
    [1, /Você tem 1 ranked.*Jogue mais 99 e volte aqui; esta fica guardada/],
  ])('com %i no histórico, a conta do que jogar concorda', async (partidas, texto) => {
    await abrirEm('/relatorio', fonteCom({ situacao: 'semRelatorio', partidas, atualizacao: emDia }));
    expect(screen.getByText(texto)).toBeVisible();
  });

  it('num relatório de busca não terminada, não manda jogar', async () => {
    const salvo = { em: '2026-12-20T21:00:00-03:00', relatorio: poucas };
    await abrirEm('/relatorio', fonteCom({ situacao: 'foraDoAr', desde: salvo.em, salvo }));
    await userEvent.click(screen.getByRole('button', { name: /Abrir o relatório/ }));
    expect(screen.getByText(/porque a busca não terminou/)).toBeVisible();
    expect(screen.getByRole('main')).not.toHaveTextContent(/faltam?\b|jogue/i);
  });

  it('com menos de 20 partidas, só diz quantas jogar', async () => {
    await abrirEm('/relatorio', fonteCom({ situacao: 'semRelatorio', partidas: 11, atualizacao: emDia }));
    expect(screen.getByText(/Jogue mais 89 e volte aqui/)).toBeVisible();
    expect(screen.queryByRole('heading', { level: 2 })).not.toBeInTheDocument();
  });
});

describe('última sessão', () => {
  const linhas = (partidas: PartidaDaSessao[]) => {
    const relatorio = { ...completo, ultimaSessao: { ...completo.ultimaSessao, partidas } };
    return abrirEm('/relatorio', fonteCom(pronta(relatorio))).then(() =>
      within(screen.getByRole('region', { name: 'Última sessão' })).getAllByRole('listitem'),
    );
  };
  /** O que o leitor de tela diz de cada partida. */
  const ouvidas = (lista: HTMLElement[]) => lista.map(li => li.querySelector('.so-leitor')?.textContent);

  it('quem ouve recebe mapa, agente e placar em texto, e o desenho fica de fora', async () => {
    const lista = await linhas(completo.ultimaSessao.partidas);
    expect(ouvidas(lista)).toEqual([
      'Sunset, Yoru, derrota por 6 a 13',
      'Ascent, Killjoy, vitória por 13 a 8',
      'Haven, Veto, vitória por 13 a 10',
    ]);
    for (const li of lista) expect(li.children[1]).toHaveAttribute('aria-hidden', 'true');
  });

  it('empate, prorrogação longa e rendição se dizem, também quando quem se rendeu estava na frente', async () => {
    const lista = await linhas(Object.values(PARTIDAS));
    expect(ouvidas(lista)).toEqual([
      'Lotus, Omen, empate por 13 a 13',
      'Split, KAY/O, vitória por 20 a 18',
      'Bind, Raze, vitória por 10 a 2, com rendição',
      'Pearl, Brimstone, derrota por 2 a 10, com rendição',
      'Icebox, Sage, derrota por 6 a 2, com rendição',
      'Abyss, Jett, vitória por 5 a 5, com rendição',
      'Fracture, derrota por 6 a 13',
    ]);
    expect(lista.map(li => li.querySelector('.nome span')?.textContent)).toEqual([
      'Omen, empate',
      'KAY/O',
      'Raze, rendição',
      'Brimstone, rendição',
      // O placar sozinho diria o contrário, ou nada
      'Sage, derrota por rendição',
      'Jett, vitória por rendição',
      '',
    ]);
  });

  it('cada round é um traço, para cima quando ganho e para baixo quando perdido', async () => {
    const lista = await linhas(Object.values(PARTIDAS));
    const tracos = (li: HTMLElement, qual: string) =>
      li.querySelector(qual)?.getAttribute('d')?.match(/M/g)?.length ?? 0;
    expect(lista.map(li => [tracos(li, '.ganhos'), tracos(li, '.perdidos')])).toEqual(
      Object.values(PARTIDAS).map(p => [p.ganhos, p.perdidos]),
    );
  });

  it('uma partida só também aparece, e com muitas as linhas encolhem', async () => {
    expect(await linhas(oitoPartidas.slice(0, 1))).toHaveLength(1);
    expect(screen.getByRole('region', { name: 'Última sessão' })).not.toHaveClass('muitas');
    cleanup();
    expect(await linhas(oitoPartidas)).toHaveLength(8);
    expect(screen.getByRole('region', { name: 'Última sessão' })).toHaveClass('muitas');
  });

  it('o filtro não mexe na sessão', async () => {
    await linhas(completo.ultimaSessao.partidas);
    const antes = screen.getByRole('region', { name: 'Última sessão' }).innerHTML;
    await userEvent.click(screen.getByRole('radio', { name: 'Últimas 20' }));
    expect(screen.getByRole('region', { name: 'Última sessão' }).innerHTML).toBe(antes);
  });
});

describe('mapas', () => {
  const secao = () => within(screen.getByRole('region', { name: 'Mapas' }));

  it('cada mapa aparece uma vez, com o placar por extenso para quem ouve', async () => {
    await abrirEm('/relatorio', fonteCom(pronta(completo)));
    const linhas = secao().getAllByRole('listitem');
    expect(linhas.map(li => li.querySelector('b')?.textContent)).toEqual(completo.mapas.lista.map(m => m.mapa));
    expect(secao().getByText('12 vitórias, 10 derrotas, 2 empates')).toHaveClass('so-leitor');
    const lotus = secao().getByText('Lotus').closest('li');
    expect(lotus?.querySelector('.placar')).toHaveAttribute('aria-hidden', 'true');
    expect(lotus?.querySelector('.placar')).toHaveTextContent('12V 10D 2E');
  });

  it('abre com o melhor e o pior, ou com o motivo de não haver', async () => {
    await abrirEm('/relatorio', fonteCom(pronta(completo)));
    expect((await abrirPainel('Mapas')).getByText('O melhor é Ascent. O pior é Sunset.')).toBeVisible();
    cleanup();
    await abrirEm('/relatorio', fonteCom(pronta(poucas)));
    expect((await abrirPainel('Mapas')).getByText(/Ainda não dá para dizer/)).toBeVisible();
  });

  it('cada partida é um ponto, com o empate no meio', async () => {
    const lista = [
      { mapa: 'Ascent', vitorias: 3, derrotas: 2, empates: 1 },
      { mapa: 'Sunset', vitorias: 1, derrotas: 4, empates: 0 },
    ];
    const mapas = { lista, melhor: null, pior: null, faltam: null };
    await abrirEm('/relatorio', fonteCom(pronta({ ...completo, mapas })));
    const linhas = secao().getAllByRole('listitem');
    expect(linhas.map(li => [...li.querySelectorAll('circle')].map(c => c.getAttribute('class')))).toEqual([
      ['vitoria', 'vitoria', 'vitoria', 'empate', 'derrota', 'derrota'],
      ['vitoria', 'derrota', 'derrota', 'derrota', 'derrota'],
    ]);
  });
});

describe('filtro das últimas partidas', () => {
  const secao = (nome: string) => screen.getByRole('region', { name: nome });
  const opcao = (nome: string) => screen.getByRole('radio', { name: nome });
  const estadoDoFiltro = () => within(secao('Seus números')).getByRole('status');
  const conselhos = () => {
    const numeros = secao('Seus números');
    const antes = [...(numeros.parentElement?.children ?? [])];
    return antes.slice(0, antes.indexOf(numeros)).map(e => e.innerHTML.replaceAll(/_r_\w+_/g, ''));
  };
  const ultimas20 = completo.filtro.cortes.at(-1) as Corte;

  it('começa com todas e diz que os conselhos não mudam', async () => {
    await abrirEm('/relatorio', fonteCom(pronta(completo)));
    expect(screen.getAllByRole('radio').map(r => r.getAttribute('aria-label'))).toEqual([
      'Todas',
      'Últimas 100',
      'Últimas 50',
      'Últimas 20',
    ]);
    expect(opcao('Todas')).toBeChecked();
    expect(estadoDoFiltro()).toBeEmptyDOMElement();
    expect((await abrirPainel('Como contamos')).getByText(completo.filtro.nota)).toBeVisible();
  });

  it('trocar muda os números na hora, sem consultar nada, e deixa os conselhos como estavam', async () => {
    const fonte = fonteCom(pronta(completo));
    await abrirEm('/relatorio', fonte);
    const antes = conselhos();
    expect(antes.length).toBeGreaterThan(2);
    const pedidos = fonte.consultar.mock.calls.length;

    await userEvent.click(opcao('Últimas 20'));

    expect(estadoDoFiltro()).toHaveTextContent(ultimas20.resumo);
    expect(estadoDoFiltro()).toHaveTextContent('20 partidas, 11 vitórias');
    expect(secao('Seus números')).toHaveTextContent('168 ADR');
    expect(secao('Armas')).toHaveTextContent('Vandal49%19%');
    expect(secao('Mapas')).toHaveTextContent('4V 1D');
    expect(conselhos()).toEqual(antes);
    expect(fonte.consultar).toHaveBeenCalledTimes(pedidos);
    expect(fonte.atualizar).not.toHaveBeenCalled();

    await userEvent.click(opcao('Todas'));
    expect(secao('Seus números')).toHaveTextContent('149 ADR');
    expect(estadoDoFiltro()).toBeEmptyDOMElement();
  });

  it('cada número traz o de todas, com o veredito e a margem, e a explicação usa o número do corte', async () => {
    await abrirEm('/relatorio', fonteCom(pronta(completo)));
    await userEvent.click(opcao('Últimas 20'));
    for (const n of ultimas20.numeros) {
      const painel = await abrirPainel(
        new RegExp(`^${valor(n.valor, n.unidade)} .*outros ${valor(n.outros, n.unidade)}`),
      );
      const texto = screen.getByRole('dialog').textContent;
      expect(texto).toContain(`${n.veredito}. A média dos outros nove da partida é ${valor(n.outros, n.unidade)}.`);
      expect(texto).toContain(
        `Em todas as partidas: ${valor(n.sempre?.valor ?? 0, n.unidade)}. ${n.sempre?.veredito}.`,
      );
      expect(texto).toContain(n.sempre?.detalhe);
      if (n.id === 'adr') expect(painel.getByText(/Com 168, em cada round/)).toBeVisible();
      await fechar();
    }
    // As palavras dos conselhos continuam explicadas com todas as partidas
    const painel = await abrirPainel('Aqueça antes da primeira');
    expect(painel.getByText(/Das suas 180 ranked/)).toBeVisible();
  });

  it('com amostra pequena, diz que faltam partidas e não mostra taxa', async () => {
    await abrirEm('/relatorio', fonteCom(pronta(completo)));
    await userEvent.click(opcao('Últimas 20'));
    expect(secao('Armas')).toHaveTextContent(ultimas20.mira.faltam ?? '?');
    expect(within(secao('Armas')).queryByRole('row', { name: /Sheriff/ })).not.toBeInTheDocument();
    expect(secao('Armas')).toHaveTextContent('Phantompoucos');
    expect((await abrirPainel('Mapas')).getByText(ultimas20.mapas.faltam ?? '?')).toBeVisible();
  });

  it('sem nenhuma arma nem número com amostra, o bloco fica e diz o que falta', async () => {
    const cortes = [
      {
        ...ultimas20,
        numeros: [],
        numerosQueFaltam: 'Faltam partidas para dizer: ADR.',
        mira: { ...ultimas20.mira, armas: [] },
      },
    ];
    await abrirEm('/relatorio', fonteCom(pronta({ ...completo, filtro: { ...completo.filtro, cortes } })));
    await userEvent.click(opcao('Últimas 20'));
    expect(secao('Seus números')).toHaveTextContent('Faltam partidas para dizer: ADR.');
    expect(secao('Armas')).toHaveTextContent('Sem HS% de Guardian e Sheriff');
    expect((await abrirPainel('Armas')).queryByText(/Média de comparação/)).not.toBeInTheDocument();
    expect(document.querySelector('ul:empty')).toBeNull();
  });

  it('a escolha sobrevive a recarregar a página e a abrir uma prova', async () => {
    await abrirEm('/relatorio', fonteCom(pronta(completo)));
    await userEvent.click(opcao('Últimas 50'));
    cleanup();
    await abrirEm('/relatorio', fonteCom(pronta(completo)));
    expect(opcao('Últimas 50')).toBeChecked();
    await userEvent.click((await abrirPainel('Joga junto')).getByRole('link', { name: 'Ver a prova' }));
    await userEvent.click(screen.getByRole('link', { name: 'Voltar ao relatório' }));
    expect(opcao('Últimas 50')).toBeChecked();
  });

  it('com 24 partidas só há as últimas 20, e a escolha de um corte que não existe volta para todas', async () => {
    sessionStorage.setItem('retake-ultimas', '100');
    await abrirEm('/relatorio', fonteCom(pronta(poucas)));
    expect(screen.getAllByRole('radio')).toHaveLength(2);
    expect(opcao('Todas')).toBeChecked();
    expect((await abrirPainel('Como contamos')).getByText(/Os pontos fortes usam sempre todas/)).toBeVisible();
  });

  it('sem partidas para cortar, o filtro não aparece', async () => {
    const filtro = { ...poucas.filtro, cortes: [] };
    await abrirEm('/relatorio', fonteCom(pronta({ ...poucas, filtro })));
    expect(screen.queryByRole('radio')).not.toBeInTheDocument();
    expect((await abrirPainel('Como contamos')).queryByText(poucas.filtro.nota)).not.toBeInTheDocument();
  });

  it('apagar os dados esquece a escolha', async () => {
    await abrirEm('/relatorio', fonteCom(pronta(completo)));
    await userEvent.click(opcao('Últimas 20'));
    expect(sessionStorage).toHaveLength(1);
    await userEvent.click((await abrirPainel('Apagar meus dados')).getByRole('button', { name: /Apagar tudo/ }));
    expect(sessionStorage).toHaveLength(0);
  });
});

describe('armas', () => {
  const secao = () => within(screen.getByRole('region', { name: 'Armas' }));
  const linha = (arma: string) => secao().getByRole('row', { name: new RegExp(`^${arma}`) });

  it('a resposta é o título, e abre com as contas', async () => {
    await abrirEm('/relatorio', fonteCom(pronta(completo)));
    const painel = await abrirPainel('Jogue de Vandal');
    const { frase, conta, comoContamos } = completo.melhorArma;
    for (const texto of [frase, conta, comoContamos, completo.mira.comoContamos])
      expect(painel.getByText(texto ?? '?')).toBeVisible();
  });

  it('sem arma recomendada, o título não manda jogar com nenhuma', async () => {
    await abrirEm('/relatorio', fonteCom(pronta(poucas)));
    expect(secao().getByRole('heading', { level: 2 })).toHaveTextContent(/^Armas$/);
    expect(secao().getByText('Vandal ou Phantom? Ainda não dá para dizer.')).toBeVisible();
  });

  it('cada arma tem uma linha só, com a taxa dos duelos e o HS% com o lado escrito', async () => {
    await abrirEm('/relatorio', fonteCom(pronta(completo)));
    const linhas = secao().getAllByRole('row').slice(1);
    expect(linhas.map(l => l.textContent)).toEqual([
      'Vandal52%26% na média',
      'Phantom45%20% abaixo',
      'Operator54%',
      'Sheriff29%42% acima',
      'Guardianpoucos36% sem certeza',
    ]);
  });

  it('a arma abre com as taxas inteiras, os duelos e a margem do HS%', async () => {
    await abrirEm('/relatorio', fonteCom(pronta(completo)));
    const painel = await abrirPainel('Phantom');
    const phantom = completo.mira.armas.find(a => a.arma === 'Phantom');
    expect(painel.getByText('Você ganha 45,1% dos duelos. Os outros com ela, 47,2%.')).toBeVisible();
    expect(painel.getByText('São 902 duelos contra arma forte.')).toBeVisible();
    expect(painel.getByText('Abaixo da média. A média é 23,8%.')).toBeVisible();
    expect(painel.getByText(/655 kills/)).toHaveTextContent(phantom?.detalhe ?? '?');
  });

  it('arma sem HS% não fala dele, e com poucos duelos não mostra taxa', async () => {
    await abrirEm('/relatorio', fonteCom(pronta(completo)));
    expect((await abrirPainel('Operator')).queryByText(/HS%/)).not.toBeInTheDocument();
    await fechar();
    expect(linha('Guardian')).toHaveTextContent('poucos');
    const guardian = await abrirPainel('Guardian');
    expect(guardian.getByText('Só 58 duelos contra arma forte: ainda é pouco para dizer.')).toBeVisible();
    expect(guardian.queryByText(/Você ganha/)).not.toBeInTheDocument();
  });

  it('diz em uma linha se ele ganha mais de perto ou de longe, e some quando não há duelos bastantes', async () => {
    const distancia = completo.melhorArma.distancia;
    await abrirEm('/relatorio', fonteCom(pronta(completo)));
    const painel = await abrirPainel(distancia?.curta ?? '?');
    expect(painel.getByText(distancia?.frase ?? '?')).toBeVisible();
    expect(painel.getByText(distancia?.conta ?? '?')).toBeVisible();
    await fechar();

    // Nas últimas 20 faltam duelos
    await userEvent.click(screen.getByRole('radio', { name: 'Últimas 20' }));
    expect(secao().queryByText(/de perto/)).not.toBeInTheDocument();
  });
});

describe('explicações', () => {
  it.each(completo.numeros.map(n => [n.nome, n] as const))(
    '%s mostra os outros e o lado, e abre com a explicação e a margem',
    async (_, n) => {
      await abrirEm('/relatorio', fonteCom(pronta(completo)));
      const painel = await abrirPainel(
        new RegExp(`^${valor(n.valor, n.unidade)} .*outros ${valor(n.outros, n.unidade)}`),
      );
      const explicacao = completo.explicacoes.find(e => e.id === n.id);
      expect(painel.getByText(`${explicacao?.oQueE} ${explicacao?.exemplo}`)).toBeVisible();
      expect(painel.getByText(new RegExp(`^${n.veredito}\\.`))).toBeVisible();
      expect(screen.getByRole('dialog')).toHaveTextContent(n.detalhe);
    },
  );

  it('nenhum lado depende da cor, e em FD menos se diz melhor', async () => {
    await abrirEm('/relatorio', fonteCom(pronta(completo)));
    const numeros = within(screen.getByRole('region', { name: 'Seus números' })).getAllByRole('listitem');
    expect(numeros.map(li => li.querySelector('small:last-of-type')?.textContent)).toEqual([
      'acima',
      'acima',
      'acima',
      'sem certeza',
      'na média',
      'sem certeza',
      'melhor',
      'acima',
    ]);
  });

  it('saldo e sessão se explicam no ponto em que aparecem, no relatório e na prova', async () => {
    await abrirEm('/ponto/primeira-da-sessao', fonteCom(pronta(completo)));
    const naProva = within(screen.getByRole('region', { name: 'Certeza' }));
    expect(naProva.getByText(/não são rounds que apareceram no placar/)).toBeVisible();
    expect(naProva.getByText(/58 abriram uma sessão/)).toBeVisible();
    await userEvent.click(screen.getByRole('link', { name: 'Voltar ao relatório' }));
    const painel = await abrirPainel('Aqueça antes da primeira');
    expect(painel.getByText(/não são rounds que apareceram no placar/)).toBeVisible();
    expect(painel.getByText(/58 abriram uma sessão/)).toBeVisible();
  });

  it('“Como contamos” explica todas as palavras do relatório', async () => {
    await abrirEm('/relatorio', fonteCom(pronta(completo)));
    await abrirPainel('Como contamos');
    for (const { oQueE, exemplo } of completo.explicacoes)
      expect(screen.getByRole('dialog')).toHaveTextContent(`${oQueE} ${exemplo}`);
    expect(screen.getByRole('dialog')).toHaveTextContent(completo.melhorArma.distancia?.conta ?? '?');
  });
});

describe('prova de um ponto', () => {
  it('mostra gráfico com tabela, tentativas, causa e treino', async () => {
    await abrirEm('/ponto/primeira-da-sessao', fonteCom(pronta(completo)));
    expect(titulos()).toEqual([
      'Aqueça antes da primeira',
      'Treino: 15 minutos antes da ranked',
      'Causa provável',
      'Testamos se é verdade',
      'Certeza alta',
    ]);
    expect(screen.getByText(primeiraDaSessao.treino?.frase ?? '?')).toBeVisible();
    expect(screen.getByRole('row', { name: '1ª +0,4 de −1,2 a +1,9 58', hidden: true })).toBeInTheDocument();
  });

  it('no gráfico, diferença de taxa leva sinal e nunca "%", também na dica e na tabela', async () => {
    const grafico = {
      titulo: 'HS% por arma',
      legenda: 'Pontos acima ou abaixo de quem estava no mesmo elo.',
      unidade: 'porcento' as const,
      barras: [
        {
          rotulo: 'Vandal',
          valor: 4.4,
          margem: [1.2, 7.6] as [number, number],
          partidas: 80,
          destaque: true,
          taxas: null,
        },
        {
          rotulo: 'Phantom',
          valor: -2,
          margem: [-6.1, 2.1] as [number, number],
          partidas: 40,
          destaque: false,
          taxas: null,
        },
      ],
    };
    const ponto = { ...(manter[0] as Ponto), grafico };
    await abrirEm('/ponto/dano', fonteCom(pronta({ ...completo, manter: [ponto] })));
    const figura = screen.getByRole('figure');
    expect(figura).toHaveClass('forte');
    act(() =>
      within(figura)
        .getByRole('group', { name: /^HS% por arma/ })
        .focus(),
    );
    await userEvent.keyboard('{Home}');
    expect(within(figura).getByRole('status')).toHaveTextContent('+4,4Vandal80 partidasmargem de +1,2 a +7,6');
    expect(
      within(figura).getByRole('row', { name: 'Vandal +4,4 de +1,2 a +7,6 80', hidden: true }),
    ).toBeInTheDocument();
    expect(
      within(figura).getByRole('row', { name: 'Phantom −2,0 de −6,1 a +2,1 40', hidden: true }),
    ).toBeInTheDocument();
    expect(figura.textContent?.replace('HS% por arma', '')).not.toContain('%');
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

  it('sem gráfico, mostra a comparação em número; sem causa e treino, nada sobra', async () => {
    await abrirEm('/ponto/pos-plant', fonteCom(pronta(completo)));
    expect(screen.getByText('61,5%')).toBeVisible();
    expect(screen.getByText(/de −6,1 a \+0,8/)).toBeVisible();
    expect(titulos()).toEqual(['Pós-plant: fique de olho', 'Testamos se é verdade', 'Certeza baixa']);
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

  it('saldo sem gráfico diz em que unidade está', async () => {
    const relatorio = { ...completo, consertar: [{ ...primeiraDaSessao, grafico: null }] };
    await abrirEm('/ponto/primeira-da-sessao', fonteCom(pronta(relatorio)));
    expect(screen.getByText(/^Em rounds a cada 10 partidas\. Com a margem de erro/)).toBeVisible();
  });

  it('de perto contra de longe, a prova traz as duas taxas dele e a margem entre elas', async () => {
    const rifle = {
      ...primeiraDaSessao,
      id: 'rifle-perto',
      unidade: 'porcento' as const,
      valor: 50.1,
      referencia: 60,
      rotuloValor: 'de perto',
      rotuloReferencia: 'de longe',
      margemDaDiferenca: [-15.2, -4.3] as [number, number],
      grafico: null,
      apoio: [],
    };
    await abrirEm('/ponto/rifle-perto', fonteCom(pronta({ ...completo, consertar: [rifle] })));
    const prova = within(screen.getByRole('region', { name: 'A prova' }));
    expect(prova.getByText('50,1%').parentElement).toHaveTextContent('50,1% de perto');
    expect(prova.getByText('60,0%').parentElement).toHaveTextContent('60,0% de longe');
    expect(prova.getByText(/a diferença vai de −15,2 a −4,3/)).toBeVisible();
  });

  it('número por partida sem gráfico diz que é por partida', async () => {
    const eco = {
      ...(manter[0] as Ponto),
      id: 'eco',
      unidade: 'porPartida' as const,
      valor: 4.2,
      referencia: 3.1,
      margemDaDiferenca: [0.4, 1.8] as [number, number],
    };
    await abrirEm('/ponto/eco', fonteCom(pronta({ ...completo, manter: [eco] })));
    expect(screen.getByText('4,2')).toBeVisible();
    expect(screen.getByText('Por partida. Com a margem de erro, a diferença vai de +0,4 a +1,8.')).toBeVisible();
  });

  it('a caixa da causa diz uma vez só que é palpite', async () => {
    await abrirEm('/ponto/primeira-da-sessao', fonteCom(pronta(completo)));
    const causa = screen.getByRole('region', { name: 'Causa provável' });
    expect(causa.textContent?.match(/palpite/gi)).toHaveLength(1);
  });

  it('mostra os números de apoio', async () => {
    await abrirEm('/ponto/primeira-da-sessao', fonteCom(pronta(completo)));
    const prova = within(screen.getByRole('region', { name: 'A prova' }));
    expect(prova.getByText('46,6%')).toBeVisible();
    expect(prova.getByText('54,1%')).toBeVisible();
    expect(prova.getByText(/27 de 58 na primeira/)).toBeVisible();
  });

  it('diz por que a certeza não é maior e o que não passou', async () => {
    await abrirEm('/ponto/agente-yoru', fonteCom(pronta(completo)));
    expect(screen.getByText(/o pior de 7 sempre parece ruim/)).toBeVisible();
    const tentativas = within(screen.getByRole('region', { name: 'Testamos se é verdade' })).getAllByRole('listitem');
    expect(tentativas.map(li => li.textContent?.split('.')[0])).toEqual(['Passou', 'Passou', 'Não passou']);
  });

  it('com gráfico e sem outros números, não sobra lista vazia', async () => {
    await abrirEm('/ponto/duelo-perto', fonteCom(pronta({ ...completo, consertar: [dueloDePerto] })));
    expect(screen.getByRole('figure')).toBeVisible();
    expect(document.querySelector('ul:empty')).toBeNull();
  });

  it('ponto que saiu do relatório tem uma saída', async () => {
    await abrirEm('/ponto/antigo', fonteCom(pronta(completo)));
    expect(titulos()).toEqual(['Esse ponto saiu do relatório']);
    expect(screen.getByRole('link', { name: 'Voltar ao relatório' })).toHaveAttribute('href', '/relatorio');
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

  it('nick que não existe, descoberto só na consulta seguinte, também leva o foco ao campo', async () => {
    const clicar = userEvent.setup({ advanceTimers: vi.advanceTimersByTime });
    const fonte = fonteCom(buscando(0), { conta: null });
    await abrirEm('/', fonte);
    await clicar.type(screen.getByLabelText('Seu nick e tag'), 'Exemplo#9999');
    await clicar.click(screen.getByRole('checkbox'));
    await clicar.keyboard('{Enter}');
    expect(screen.getByRole('main')).toHaveFocus();
    fonte.responder({ situacao: 'naoEncontrado' });
    await passar(5000);
    expect(screen.getByRole('heading', { level: 1 })).toHaveTextContent('Esse nick não existe');
    expect(screen.getByLabelText('Seu nick e tag')).toHaveFocus();
  });

  it('acompanha a busca até o relatório ficar pronto', async () => {
    const fonte = fonteCom(buscando(64));
    await abrirEm('/relatorio', fonte);
    expect(titulos()[0]).toBe('Baixando suas partidas');
    expect(screen.getByText(/o relatório fica salvo/)).toHaveClass('lead');
    expect(screen.getByRole('banner')).toHaveTextContent('buscando partidas');
    fonte.responder(buscando(99));
    await passar(3000);
    expect(titulos()[0]).toBe('Baixando suas partidas');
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
    expect(titulos()[0]).toBe('Baixando suas partidas');
    expect(screen.getByText(/Já baixamos 70 das suas ranked/)).toBeVisible();
    expect(screen.queryByText(/O Retake não respondeu agora/)).not.toBeInTheDocument();
  });

  const semEspera =
    'Por enquanto, você não precisa fazer nada. Pode fechar a página: a busca continua, e o relatório fica salvo.';
  const conselhos = (em: string) => `Os conselhos aparecem a partir de 100 partidas, em ${em}`;

  it.each([
    [
      0,
      'Estamos buscando as suas ranked mais recentes, até 200.',
      `${conselhos('cerca de 5')}\u00a0min; as 200 levam uns 10\u00a0min.`,
    ],
    [
      1,
      'Já baixamos 1 ranked, a sua mais recente, de até 200.',
      `${conselhos('cerca de 5')}\u00a0min; as 200 levam uns 10\u00a0min.`,
    ],
    [
      64,
      'Já baixamos 64 das suas ranked mais recentes, de até 200.',
      `${conselhos('cerca de 2')}\u00a0min; as 200 levam uns 7\u00a0min.`,
    ],
    [
      99,
      'Já baixamos 99 das suas ranked mais recentes, de até 200.',
      `${conselhos('cerca de 1')}\u00a0min; as 200 levam uns 6\u00a0min.`,
    ],
    [100, 'Já baixamos 100 das suas ranked mais recentes, de até 200.', 'As 200 levam uns 5\u00a0min.'],
    [150, 'Já baixamos 150 das suas ranked mais recentes, de até 200.', 'As 200 levam uns 3\u00a0min.'],
  ])('com %i baixadas, diz que é o site baixando, sem pedir para jogar', async (baixadas, inicio, tempos) => {
    await abrirEm('/relatorio', fonteCom(buscando(baixadas)));
    expect(titulos()[0]).toBe(baixadas < 100 ? 'Baixando suas partidas' : 'Já dá para montar os conselhos');
    const tela = screen.getByRole('main');
    expect(tela.querySelector('.lead')?.textContent).toBe(`${inicio} ${semEspera} ${tempos}`);
    expect(tela).not.toHaveTextContent(/faltam?\b|jogue/i);
  });

  it.each([64, 120])('com %i baixadas e sem estimativa do servidor, não promete tempo nenhum', async baixadas => {
    const progresso = { baixadas, limite: 200, segundosPorPartida: null, parcial: null };
    await abrirEm('/relatorio', fonteCom({ situacao: 'buscando', progresso }));
    expect(screen.getByRole('main').querySelector('.lead')?.textContent).toBe(
      `Já baixamos ${baixadas} das suas ranked mais recentes, de até 200. ${semEspera}${baixadas < 100 ? ' Os conselhos aparecem a partir de 100 partidas.' : ''}`,
    );
  });

  it('com as 200 baixadas e a busca ainda na fila, não promete tempo', async () => {
    await abrirEm('/relatorio', fonteCom(buscando(200)));
    expect(screen.getByRole('main').querySelector('.lead')?.textContent).toBe(
      `Já baixamos 200 das suas ranked mais recentes, de até 200. ${semEspera}`,
    );
  });

  it('os números que aparecem durante a busca já se explicam', async () => {
    await abrirEm('/relatorio', fonteCom(buscando(64, completo)));
    expect(screen.getByRole('region', { name: 'O que já dá para ver' })).toBeVisible();
    const clicar = userEvent.setup({ advanceTimers: vi.advanceTimersByTime });
    const painel = await abrirPainel(/^149 ADR/, clicar.click);
    expect(painel.getByText(new RegExp(completo.explicacoes[0]?.oQueE ?? '-'))).toBeVisible();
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
    const clicar = userEvent.setup({ advanceTimers: vi.advanceTimersByTime });
    // Com o relatório inteiro o botão fica no nick; com poucas partidas ele já está na tela.
    if (relatorio === completo) await abrirPainel('Exemplo#0000', clicar.click);
    expect(screen.getByText(/^Partidas buscadas /)).toBeVisible();
    const andando = { situacao: 'pronta' as const, relatorio, atualizacao: { ...emDia, emAndamento: true } };
    fonte.responder(andando);
    const botao = screen.getByRole('button', { name: 'Buscar partidas novas' });
    await clicar.click(botao);
    await passar(0);
    expect(fonte.atualizar).toHaveBeenCalledTimes(1);
    expect(screen.getByText('Buscando partidas novas…')).toBeVisible();
    expect(screen.getByRole('banner')).toHaveTextContent('buscando partidas novas');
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
    const painel = await abrirPainel('Exemplo#0000', clicar.click);
    await clicar.click(painel.getByRole('button', { name: 'Buscar partidas novas' }));
    await passar(0);
    expect(screen.getByText('Dá para buscar de novo daqui a 3 minutos.')).toBeVisible();
    expect(titulos()[0]).toBe('Aqueça antes da primeira');
  });

  it('com a fonte fora, quem tem relatório vê o último com a data', async () => {
    vi.setSystemTime('2026-12-20T22:00:00-03:00');
    const atualizacao = { em: '2026-12-19T20:10:00-03:00', emAndamento: true, foraDesde: '2026-12-20T21:40:00-03:00' };
    await abrirEm('/relatorio', fonteCom({ situacao: 'pronta', relatorio: completo, atualizacao }));
    expect(titulos()[0]).toBe('Aqueça antes da primeira');
    expect(screen.getByRole('banner')).toHaveTextContent('fonte das partidas fora do ar');
    await abrirPainel('Exemplo#0000', userEvent.setup({ advanceTimers: vi.advanceTimersByTime }).click);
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
    fonte.consultar.mockResolvedValue({ consulta: pronta(completo) });
    for (let s = 0; s < 45; s++) await passar(1000);
    expect(titulos()[0]).toBe('Aqueça antes da primeira');
  });
});

describe('dados do jogador', () => {
  const apagar = async () => {
    await userEvent.click(
      (await abrirPainel('Apagar meus dados')).getByRole('button', { name: 'Apagar tudo de Exemplo#0000' }),
    );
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
    await act(async () => soltar({ consulta: pronta(completo) }));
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

  it.each(['/', '/relatorio', '/ponto/primeira-da-sessao', '/nao-existe'])(
    'os avisos da Riot e os créditos estão em %s',
    async caminho => {
      await abrirEm(caminho, fonteCom(pronta(completo)));
      const rodape = within(screen.getByRole('contentinfo'));
      expect(rodape.getByText(/não é endossado pela Riot Games/)).toBeVisible();
      expect(rodape.getByText(/política “Legal Jibber Jabber”/)).toBeVisible();
      const creditos = await abrirPainel('Créditos');
      expect(creditos.getByText(/são marcas da Riot Games, Inc/)).toBeVisible();
    },
  );
});
