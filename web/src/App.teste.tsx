import { act, cleanup, render, screen, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { App } from './App';
import { Recusada, type Consulta, type Corte, type Fonte, type Painel, type Ponto, type Relatorio } from './dados';
import { abrir, emDia } from './dados/exemplos/estados';
import { completo, manter, poucas, primeiraDaSessao, semDefeito } from './dados/exemplos/relatorio';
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
  it('o primeiro conselho é o título da página e os blocos seguem a ordem', async () => {
    await abrirEm('/relatorio', fonteCom(pronta(completo)));
    expect(titulos()[0]).toBe('Aqueça antes da primeira');
    expect(screen.getAllByRole('heading', { level: 2 }).map(h => h.textContent)).toEqual([
      'Depois disso',
      'Continue fazendo',
      'Lugares para rever',
      'Escolha as partidas',
      'Números principais',
      'Armas',
      'Mapas',
    ]);
  });

  it.each([
    ['nada a consertar', semDefeito],
    ['poucas partidas', poucas],
  ])('com %s, o que se lê vem na mesma ordem, e o filtro depois dos pontos', async (_, relatorio) => {
    await abrirEm('/relatorio', fonteCom(pronta(relatorio)));
    expect(
      screen
        .getAllByRole('heading', { level: 2 })
        .map(h => h.textContent)
        .slice(1),
    ).toEqual(['Escolha as partidas', 'Números principais', 'Armas', 'Mapas']);
    expect(screen.getByText(relatorio.resumo)).toBeVisible();
  });

  it('o primeiro ponto já diz o custo e o treino curto, sem repetir o resumo', async () => {
    await abrirEm('/relatorio', fonteCom(pronta(completo)));
    const ordem = within(screen.getByRole('region', { name: 'Aqueça antes da primeira' }));
    expect(ordem.getByText(primeiraDaSessao.efeito)).toBeVisible();
    expect(ordem.getByRole('heading', { name: 'Treino: 15 minutos antes da ranked' })).toBeVisible();
    expect(ordem.getByText(primeiraDaSessao.treino?.curta ?? '?')).toBeVisible();
    expect(screen.queryByText(completo.resumo)).not.toBeInTheDocument();
  });

  it('sem treino, o primeiro ponto não deixa o lugar dele', async () => {
    const { consulta } = await abrir('relatorio-so-de-olho');
    await abrirEm('/relatorio', fonteCom(consulta));
    expect(screen.queryByText(/^Treino/)).not.toBeInTheDocument();
    expect(document.querySelector('.treino')).toBeNull();
  });

  it('os outros pontos têm todos a mesma forma, com o treino inteiro para abrir', async () => {
    await abrirEm('/relatorio', fonteCom(pronta(completo)));
    const pontos = ['Depois disso', 'Continue fazendo'].flatMap(nome =>
      within(screen.getByRole('region', { name: nome })).getAllByRole('heading', { level: 3 }),
    );
    expect(pontos).toHaveLength(6);
    expect(new Set(pontos.map(h => h.closest('ul')?.className)).size).toBe(1);
    for (const { titulo, efeito } of [...completo.consertar.slice(1), ...completo.manter]) {
      expect(pontos.find(h => h.textContent?.trim().endsWith(titulo))?.closest('li')).toHaveTextContent(efeito);
    }
    const treino = screen.getByText('Treino: 20 minutos no custom').closest('details') as HTMLDetailsElement;
    expect(treino.open).toBe(false);
    await userEvent.click(treino.querySelector('summary') as HTMLElement);
    expect(treino.open).toBe(true);
    expect(treino).toHaveTextContent(completo.consertar[1]?.treino?.frase ?? '?');
  });

  it('não diz o que foi descartado', async () => {
    await abrirEm('/relatorio', fonteCom(pronta(completo)));
    expect(screen.queryByText(/Parecia defeito/)).not.toBeInTheDocument();
  });

  it('listas vazias não deixam bloco nem título solto', async () => {
    const { consulta } = await abrir('relatorio-vazio');
    await abrirEm('/relatorio', fonteCom(consulta));
    expect(titulos()).toEqual(['Aqueça antes da primeira', 'Armas', 'Vandal ou Phantom? Ainda não dá para dizer']);
    expect(document.querySelector('figure, table, ul:empty')).toBeNull();
  });

  it('cada lugar para rever diz a frase, o que olhar e a certeza, com o mapa descrito', async () => {
    await abrirEm('/relatorio', fonteCom(pronta(completo)));
    const secao = within(screen.getByRole('region', { name: 'Lugares para rever' }));
    expect(secao.getAllByRole('heading', { level: 3 }).map(h => h.textContent)).toEqual(
      completo.lugares.map(l => l.titulo),
    );
    for (const { frase, rever, desenho } of completo.lugares) {
      expect(secao.getByText(frase)).toBeVisible();
      expect(secao.getByText(rever)).toBeVisible();
      const mapa = secao.getByRole('img', { name: desenho.descricao });
      expect(mapa).toHaveAttribute('viewBox', `0 0 ${desenho.largura} ${desenho.altura}`);
      expect(mapa.querySelector('.mortes')).toHaveAttribute('d', desenho.mortes);
      expect(secao.getByText(desenho.legenda)).toBeVisible();
    }
    expect(secao.getAllByText(/^Certeza (alta|média)$/)).toHaveLength(2);
    expect(secao.getByText(completo.lugares[0]?.porQueNaoMais ?? '?')).toBeInTheDocument();
  });

  it.each([
    ['com conselhos', completo],
    ['sem nada a consertar', semDefeito],
    ['com poucas partidas', poucas],
  ])('sem lugar fora do normal, não há seção nem aviso, %s', async (_, relatorio) => {
    await abrirEm('/relatorio', fonteCom(pronta({ ...relatorio, lugares: [] })));
    expect(screen.queryByRole('heading', { name: /lugar/i })).not.toBeInTheDocument();
    expect(screen.queryByText(/lugares? para rever|fora do normal/i)).not.toBeInTheDocument();
  });

  it('sem nada a consertar mas com um lugar, a abertura não diz que não achou nada', async () => {
    const { consulta } = await abrir('nada-com-lugar');
    await abrirEm('/relatorio', fonteCom(consulta));
    expect(screen.getByRole('region', { name: 'Lugares para rever' })).toBeVisible();
    expect(screen.getByText(/O que vale rever é só o que está em/)).toBeVisible();
    expect(screen.queryByText(/nada se separou do acaso/)).not.toBeInTheDocument();
  });

  it('certeza baixa em primeiro lugar não vira ordem', async () => {
    const { consulta } = await abrir('relatorio-so-de-olho');
    await abrirEm('/relatorio', fonteCom(consulta));
    expect(screen.getByText('Fique de olho')).toBeVisible();
    expect(screen.queryByText('Conserte primeiro')).not.toBeInTheDocument();
  });

  it('sem nada a consertar, mostra os fortes, os mapas e as armas', async () => {
    await abrirEm('/relatorio', fonteCom(pronta(semDefeito)));
    expect(titulos()[0]).toBe('Nada a consertar');
    expect(titulos()).toEqual(expect.arrayContaining(['Continue fazendo', 'Mapas', 'Armas', 'Números principais']));
    expect(screen.queryByText('Conserte primeiro')).not.toBeInTheDocument();
  });

  it('marca só a arma recomendada', async () => {
    await abrirEm('/relatorio', fonteCom(pronta(completo)));
    const marcas = within(screen.getByRole('region', { name: 'Armas' })).getAllByText('recomendada');
    expect(marcas.map(m => m.closest('li')?.querySelector('b')?.textContent)).toEqual(['Vandal']);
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

describe('mapas', () => {
  const secao = (nome: string) => within(screen.getByRole('region', { name: nome }));

  it('cada mapa aparece uma vez, com o placar por extenso para quem ouve', async () => {
    await abrirEm('/relatorio', fonteCom(pronta(completo)));
    const linhas = secao('Mapas').getAllByRole('listitem');
    expect(linhas.map(li => li.querySelector('b')?.textContent)).toEqual(completo.mapas.lista.map(m => m.mapa));
    expect(secao('Mapas').getAllByText('Ascent')).toHaveLength(1);
    expect(secao('Mapas').getByText('melhor').closest('li')).toHaveTextContent('Ascent');
    expect(secao('Mapas').getByText('pior').closest('li')).toHaveTextContent('Sunset');
    expect(secao('Mapas').getByText('12 vitórias, 10 derrotas, 2 empates')).toHaveClass('so-leitor');
    const lotus = secao('Mapas').getByText('Lotus').closest('li');
    expect(lotus?.querySelector('.placar')).toHaveAttribute('aria-hidden', 'true');
    expect(lotus?.querySelector('.placar')).toHaveTextContent('12V 10D 2E');
  });

  it('sem melhor nem pior, fica só a lista e o motivo', async () => {
    await abrirEm('/relatorio', fonteCom(pronta(poucas)));
    const mapas = secao('Mapas');
    expect(mapas.queryByText('melhor')).not.toBeInTheDocument();
    expect(mapas.getByText(/Ainda não dá para dizer/)).toBeVisible();
  });

  it('a barra de cada mapa divide o placar, com o empate no meio, e afina com poucas partidas', async () => {
    const lista = [
      { mapa: 'Ascent', vitorias: 6, derrotas: 3, empates: 1 },
      { mapa: 'Sunset', vitorias: 1, derrotas: 4, empates: 0 },
    ];
    await abrirEm(
      '/relatorio',
      fonteCom(pronta({ ...completo, mapas: { lista, melhor: null, pior: null, faltam: null } })),
    );
    const barras = secao('Mapas')
      .getAllByRole('listitem')
      .map(li => li.querySelector<HTMLElement>('.barra'));
    expect(barras.map(b => b?.closest('li')?.className)).toEqual(['', 'poucas']);
    expect(
      barras.map(b => [...(b?.children ?? [])].map(i => [i.className, (i as HTMLElement).style.flexGrow])),
    ).toEqual([
      [
        ['vitorias', '6'],
        ['empates', '1'],
        ['derrotas', '3'],
      ],
      [
        ['vitorias', '1'],
        ['derrotas', '4'],
      ],
    ]);
  });
});

describe('filtro das últimas partidas', () => {
  const secao = (nome: string) => screen.getByRole('region', { name: nome });
  const opcao = (nome: string) => screen.getByRole('radio', { name: nome });
  const estadoDoFiltro = () => within(secao('Escolha as partidas')).getByRole('status');
  const conselhos = () => {
    const filtro = secao('Escolha as partidas');
    const antes = [...(filtro.parentElement?.children ?? [])];
    return antes.slice(0, antes.indexOf(filtro)).map(e => e.innerHTML.replaceAll(/_r_\w+_/g, ''));
  };
  const ultimas20 = completo.filtro.cortes.at(-1) as Corte;

  it('começa com todas e diz que os conselhos não mudam', async () => {
    await abrirEm('/relatorio', fonteCom(pronta(completo)));
    expect(screen.getAllByRole('radio').map(r => r.closest('label')?.textContent)).toEqual([
      'Todas as 180',
      'Últimas 100',
      'Últimas 50',
      'Últimas 20',
    ]);
    expect(opcao('Todas as 180')).toBeChecked();
    expect(secao('Escolha as partidas')).toHaveTextContent(completo.filtro.nota);
    expect(secao('Escolha as partidas')).not.toHaveTextContent('igual ao de sempre');
    expect(screen.queryByText(/em todas$/)).not.toBeInTheDocument();
  });

  it('trocar muda os números na hora, sem consultar nada, e deixa os conselhos como estavam', async () => {
    const fonte = fonteCom(pronta(completo));
    await abrirEm('/relatorio', fonte);
    const antes = conselhos();
    expect(antes.length).toBeGreaterThan(2);
    const pedidos = fonte.consultar.mock.calls.length;

    await userEvent.click(opcao('Últimas 20'));

    expect(estadoDoFiltro()).toHaveTextContent(ultimas20.resumo);
    for (const nome of ['Números principais', 'Armas', 'Mapas'])
      expect(secao(nome)).toHaveTextContent('Últimas 20 partidas.');
    expect(conselhos()).toEqual(antes);
    expect(fonte.consultar).toHaveBeenCalledTimes(pedidos);
    expect(fonte.atualizar).not.toHaveBeenCalled();

    await userEvent.click(opcao('Todas as 180'));
    expect(secao('Números principais')).not.toHaveTextContent('Últimas');
    expect(estadoDoFiltro()).toBeEmptyDOMElement();
  });

  it('cada número traz o de todas, com o veredito e a margem, e a explicação usa o número do corte', async () => {
    await abrirEm('/relatorio', fonteCom(pronta(completo)));
    await userEvent.click(opcao('Últimas 20'));
    for (const n of ultimas20.numeros) {
      const linha = within(secao('Números principais')).getByText(n.nome).closest('li');
      expect(linha).toHaveTextContent(n.veredito);
      expect(linha).toHaveTextContent(`outros ${valor(n.outros, n.unidade)}`);
      expect(linha).toHaveTextContent(`em todas ${n.sempre?.veredito}`);
      expect(linha).toHaveTextContent(n.sempre?.detalhe ?? '?');
      // Cada veredito com a sua marca: contra a média e contra o de sempre
      const [media, sempre] = [...(linha?.querySelectorAll('summary svg path') ?? [])].map(p => p.getAttribute('d'));
      expect(sempre).toBeTruthy();
      expect(media === sempre).toBe(n.sinal === n.sempre?.sinal);
    }
    const adr = within(secao('Números principais')).getByText('ADR').closest('li');
    expect(adr).toHaveTextContent('149 em todas Melhorou');
    expect(adr).toHaveTextContent('Com 168, em cada round');
    // As palavras dos conselhos continuam explicadas com todas as partidas
    expect(screen.getByText('Sessão: o que é').parentElement).toHaveTextContent('Das suas 180 ranked');
  });

  it('com amostra pequena, diz que faltam partidas e não mostra taxa', async () => {
    await abrirEm('/relatorio', fonteCom(pronta(completo)));
    await userEvent.click(opcao('Últimas 20'));
    expect(secao('Armas')).toHaveTextContent(ultimas20.mira.faltam ?? '?');
    expect(within(secao('Armas')).queryByText('Sheriff')).not.toBeInTheDocument();
    expect(secao('Mapas')).toHaveTextContent(ultimas20.mapas.faltam ?? '?');
    expect(secao('Armas')).toHaveTextContent('poucos duelos ainda');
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
    expect(secao('Números principais')).toHaveTextContent('Faltam partidas para dizer: ADR.');
    expect(secao('Armas')).toHaveTextContent('Sem HS% de Guardian e Sheriff');
    expect(secao('Armas')).not.toHaveTextContent('Média de comparação');
    expect(document.querySelector('ul:empty')).toBeNull();
  });

  it('a escolha sobrevive a recarregar a página e a abrir uma prova', async () => {
    await abrirEm('/relatorio', fonteCom(pronta(completo)));
    await userEvent.click(opcao('Últimas 50'));
    cleanup();
    await abrirEm('/relatorio', fonteCom(pronta(completo)));
    expect(opcao('Últimas 50')).toBeChecked();
    await userEvent.click(screen.getAllByRole('link', { name: /Ver a prova/ })[0] as HTMLElement);
    await userEvent.click(screen.getByRole('link', { name: 'Voltar ao relatório' }));
    expect(opcao('Últimas 50')).toBeChecked();
  });

  it('com 24 partidas só há as últimas 20, e a escolha de um corte que não existe volta para todas', async () => {
    sessionStorage.setItem('retake-ultimas', '100');
    await abrirEm('/relatorio', fonteCom(pronta(poucas)));
    expect(screen.getAllByRole('radio')).toHaveLength(2);
    expect(opcao('Todas as 24')).toBeChecked();
    expect(secao('Escolha as partidas')).toHaveTextContent('Os pontos fortes usam sempre todas');
  });

  it('sem partidas para cortar, o filtro não aparece', async () => {
    const filtro = { ...poucas.filtro, cortes: [] };
    await abrirEm('/relatorio', fonteCom(pronta({ ...poucas, filtro })));
    expect(screen.queryByRole('radio')).not.toBeInTheDocument();
    expect(screen.queryByText(/Vale daqui para baixo/)).not.toBeInTheDocument();
  });

  it('apagar os dados esquece a escolha', async () => {
    await abrirEm('/relatorio', fonteCom(pronta(completo)));
    await userEvent.click(opcao('Últimas 20'));
    expect(sessionStorage).toHaveLength(1);
    await userEvent.click(screen.getByText('Apagar meus dados'));
    await userEvent.click(screen.getByRole('button', { name: /Apagar tudo/ }));
    expect(sessionStorage).toHaveLength(0);
  });
});

describe('armas', () => {
  const secao = () => within(screen.getByRole('region', { name: 'Armas' }));
  const linha = (arma: string) => secao().getByText(arma, { selector: 'b' }).closest('li') as HTMLElement;

  it('diz a resposta, as taxas dele e a dos outros com a mesma arma, e como contou', async () => {
    await abrirEm('/relatorio', fonteCom(pronta(completo)));
    expect(secao().getByRole('heading', { level: 3 })).toHaveTextContent('Vandal ou Phantom? Jogue de Vandal');
    expect(linha('Vandal')).toHaveTextContent('1.846 duelos');
    expect(within(linha('Vandal')).getByText('52%')).toBeVisible();
    expect(within(linha('Vandal')).getByText('outros 48%')).toBeVisible();
    const como = secao().getByText('Como contamos').parentElement;
    expect(como).toHaveTextContent(completo.melhorArma.comoContamos);
    expect(como).toHaveTextContent(completo.melhorArma.conta ?? '?');
    expect(como).toHaveTextContent(completo.mira.comoContamos);
  });

  it('diz em uma linha se ele ganha mais de perto ou de longe, e some quando não há duelos bastantes', async () => {
    const distancia = completo.melhorArma.distancia;
    await abrirEm('/relatorio', fonteCom(pronta(completo)));
    expect(secao().getByText(distancia?.frase ?? '?')).toBeVisible();
    expect(secao().getByText('Como contamos').parentElement).toHaveTextContent(distancia?.conta ?? '?');

    // Nas últimas 20 faltam duelos
    await userEvent.click(screen.getByRole('radio', { name: 'Últimas 20' }));
    expect(secao().queryByText(/até 10 m/)).not.toBeInTheDocument();
    expect(secao().queryByText(/Na distância/)).not.toBeInTheDocument();
  });

  it('cada arma tem uma linha só, e o HS% vem com o veredito e abre a margem', async () => {
    await abrirEm('/relatorio', fonteCom(pronta(completo)));
    const nomes = secao()
      .getAllByRole('listitem')
      .map(li => li.querySelector('b')?.textContent);
    expect(nomes).toEqual(['Vandal', 'Phantom', 'Operator', 'Sheriff', 'Guardian']);
    const phantom = completo.mira.armas.find(a => a.arma === 'Phantom');
    expect(linha('Phantom')).toHaveTextContent('20,1%de HS%média 23,8%');
    expect(linha('Phantom')).toHaveTextContent('HS% Abaixo da média');
    const detalhe = within(linha('Phantom')).getByText(/655 kills/);
    expect(detalhe).not.toBeVisible();
    await userEvent.click(linha('Phantom').querySelector('summary') as HTMLElement);
    expect(detalhe).toBeVisible();
    expect(detalhe).toHaveTextContent(phantom?.detalhe ?? '?');
  });

  it('arma sem HS% não abre, e a que tem poucos duelos ainda mostra o dela', async () => {
    await abrirEm('/relatorio', fonteCom(pronta(completo)));
    expect(linha('Operator').querySelector('details')).toBeNull();
    expect(linha('Operator')).not.toHaveTextContent('HS%');
    expect(linha('Guardian')).toHaveTextContent('poucos duelos ainda');
    expect(linha('Guardian')).toHaveTextContent('36,4%de HS%');
  });

  it('com poucos duelos, não mostra taxa nenhuma da arma', async () => {
    await abrirEm('/relatorio', fonteCom(pronta(poucas)));
    expect(secao().getByRole('heading', { level: 3 })).toHaveTextContent('Ainda não dá para dizer');
    expect(linha('Phantom')).toHaveTextContent('64 duelos');
    expect(linha('Phantom')).toHaveTextContent('poucos duelos ainda');
    expect(linha('Phantom')).not.toHaveTextContent('dos duelos');
  });
});

describe('explicações', () => {
  const abrirLinha = async (nome: string) => {
    const linha = screen.getByText(nome, { selector: 'summary b' }).closest('details') as HTMLDetailsElement;
    expect(linha.open).toBe(false);
    await userEvent.click(linha.querySelector('summary') as HTMLElement);
    return linha;
  };

  it.each(completo.numeros.map(n => [n.nome, n] as const))(
    '%s mostra o significado sempre e abre com a explicação',
    async (nome, numero) => {
      await abrirEm('/relatorio', fonteCom(pronta(completo)));
      expect(screen.getByText(numero.significado)).toBeVisible();
      const explicacao = completo.explicacoes.find(e => e.id === numero.id);
      const linha = await abrirLinha(nome);
      expect(linha.open).toBe(true);
      expect(linha).toHaveTextContent(`${explicacao?.oQueE} ${explicacao?.exemplo}`);
      expect(linha).toHaveTextContent(numero.detalhe);
    },
  );

  it('número na média não fala em certeza, e com a margem fora do zero diz o lado', async () => {
    await abrirEm('/relatorio', fonteCom(pronta(completo)));
    const numeros = within(screen.getByRole('region', { name: 'Números principais' }));
    expect(numeros.getByText('HS%').closest('li')).not.toHaveTextContent(/certeza/i);
    expect(numeros.getByText('KAST').closest('li')).toHaveTextContent('Acima, sem certeza');
  });

  it('a certeza abre com o motivo dela e o que a palavra quer dizer', async () => {
    await abrirEm('/relatorio', fonteCom(pronta(completo)));
    const selo = screen.getAllByText('Certeza média', { selector: 'summary' })[0] as HTMLElement;
    await userEvent.click(selo);
    expect(selo.parentElement).toHaveTextContent(/o pior de 7 sempre parece ruim/);
    expect(selo.parentElement).toHaveTextContent(/Certeza alta passou em todos os testes/);
  });

  it('saldo e sessão se explicam no ponto em que aparecem, no relatório e na prova', async () => {
    await abrirEm('/ponto/primeira-da-sessao', fonteCom(pronta(completo)));
    expect(screen.getByText('Saldo: o que é').parentElement).toHaveTextContent(
      /não são rounds que apareceram no placar/,
    );
    expect(screen.getByText('Sessão: o que é').parentElement).toHaveTextContent(/58 abriram uma sessão/);
  });

  it.each([
    ['com o que consertar', completo],
    ['só com pontos fortes', semDefeito],
  ])('o relatório explica cada palavra uma vez só, %s', async (_, relatorio) => {
    await abrirEm('/relatorio', fonteCom(pronta(relatorio)));
    expect(screen.getAllByText('Saldo: o que é')).toHaveLength(1);
  });
});

describe('prova de um ponto', () => {
  it('mostra gráfico com tabela, tentativas, causa e treino', async () => {
    await abrirEm('/ponto/primeira-da-sessao', fonteCom(pronta(completo)));
    expect(titulos()).toEqual([
      'Aqueça antes da primeira',
      'Testamos se é verdade',
      'Causa provável',
      '15 minutos antes da ranked',
    ]);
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
    expect(titulos()).toEqual(['Pós-plant: fique de olho', 'Testamos se é verdade']);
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
    expect(screen.getByRole('region', { name: 'O que já dá para ver' })).toHaveTextContent(
      completo.explicacoes[0]?.oQueE ?? '-',
    );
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
    fonte.consultar.mockResolvedValue({ consulta: pronta(completo) });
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
    'o aviso de não endosso está em %s',
    async caminho => {
      await abrirEm(caminho, fonteCom(pronta(completo)));
      expect(within(screen.getByRole('contentinfo')).getByText(/não é endossado pela Riot Games/)).toBeVisible();
    },
  );
});
