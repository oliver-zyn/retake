import { act, renderHook } from '@testing-library/react';
import { afterEach, beforeEach, expect, it, vi } from 'vitest';
import { Recusada, type Consulta, type Fonte, type Painel } from './dados';
import { emDia } from './dados/exemplos/estados';
import { evolucao } from './dados/exemplos/evolucao';
import { completo } from './dados/exemplos/relatorio';
import { useRetake } from './useRetake';

const painel = (consulta: Consulta): Painel => ({ consulta, meta: null });
const pronta = painel({ situacao: 'pronta', relatorio: completo, atualizacao: emDia });
const atualizando = painel({ situacao: 'pronta', relatorio: completo, atualizacao: { ...emDia, emAndamento: true } });
const prontaForaDoAr = painel({
  situacao: 'pronta',
  relatorio: completo,
  atualizacao: { ...emDia, emAndamento: true, foraDesde: '2026-12-20T21:40:00-03:00' },
});
const buscando = (segundosPorPartida: number, baixadas = 64) =>
  painel({ situacao: 'buscando', progresso: { baixadas, limite: 200, segundosPorPartida, parcial: null } });
const foraDoAr = painel({ situacao: 'foraDoAr', desde: '2026-12-20T21:40:00-03:00', salvo: null });

const depoisDe = <T>(ms: number, valor: T) => new Promise<T>(resolver => setTimeout(() => resolver(valor), ms));
const passar = (ms: number) => act(() => vi.advanceTimersByTimeAsync(ms));

async function montar(inicial: Painel) {
  const fonte = {
    contaSalva: vi.fn<Fonte['contaSalva']>(() => 'Antiga#0001'),
    buscaLigada: vi.fn<Fonte['buscaLigada']>(async () => true),
    analisar: vi.fn<Fonte['analisar']>(async () => pronta),
    consultar: vi.fn<Fonte['consultar']>(async () => inicial),
    atualizar: vi.fn<Fonte['atualizar']>(async () => atualizando),
    assumirMeta: vi.fn<Fonte['assumirMeta']>(async () => evolucao),
    desfazerMeta: vi.fn<Fonte['desfazerMeta']>(async () => {}),
    apagarTudo: vi.fn<Fonte['apagarTudo']>(async () => {}),
  };
  const { result } = renderHook(() => useRetake(fonte));
  await passar(0);
  fonte.consultar.mockClear();
  return { fonte, retake: result };
}

beforeEach(() => void vi.useFakeTimers());
afterEach(() => void vi.useRealTimers());

it('trocar de nick com a busca do antigo em andamento fica com o novo', async () => {
  const { fonte, retake } = await montar(buscando(3));
  fonte.analisar.mockImplementation(() => depoisDe(4000, pronta));
  act(() => void retake.current.analisar('Nova#0002'));
  await passar(4000);
  expect(fonte.consultar).toHaveBeenCalled();
  expect(retake.current.conta).toBe('Nova#0002');
  expect(retake.current.painel).toBe(pronta);
});

it('análise que falha não perde a primeira consulta, ainda a caminho', async () => {
  const fonte: Fonte = {
    contaSalva: () => 'Antiga#0001',
    buscaLigada: async () => true,
    analisar: () => Promise.reject(new Error('rede')),
    consultar: () => depoisDe(5000, pronta),
    atualizar: async () => pronta,
    assumirMeta: async () => evolucao,
    desfazerMeta: async () => {},
    apagarTudo: async () => {},
  };
  const { result } = renderHook(() => useRetake(fonte));
  await act(() => result.current.analisar('Nova#0002').catch(() => {}));
  await passar(5000);
  expect(result.current.conta).toBe('Antiga#0001');
  expect(result.current.painel).toBe(pronta);
});

it('de duas consultas, vale a última pedida, não a última a chegar', async () => {
  const { fonte, retake } = await montar(foraDoAr);
  fonte.consultar.mockImplementationOnce(() => depoisDe(2000, buscando(3)));
  fonte.consultar.mockImplementationOnce(() => depoisDe(1000, pronta));
  act(() => {
    void retake.current.consultar();
    void retake.current.consultar();
  });
  await passar(2000);
  expect(retake.current.painel).toBe(pronta);
});

it.each([
  ['assumir a meta', 'assumirMeta', evolucao, 'Antiga#0001'],
  ['apagar tudo', 'apagarTudo', undefined, null],
] as const)('consulta pedida antes de %s não desfaz a ação', async (_, acao, meta, conta) => {
  const { fonte, retake } = await montar(pronta);
  fonte.consultar.mockImplementation(() => depoisDe(1000, pronta));
  act(() => void retake.current.consultar());
  await act(() => retake.current[acao]('primeira-da-sessao'));
  await passar(1000);
  expect(retake.current.painel?.meta).toBe(meta);
  expect(retake.current.conta).toBe(conta);
});

it('consulta pedida antes de desfazer a meta não a traz de volta', async () => {
  const comMeta = { ...pronta, meta: evolucao };
  const { fonte, retake } = await montar(comMeta);
  fonte.consultar.mockImplementation(() => depoisDe(1000, comMeta));
  act(() => void retake.current.consultar());
  await act(() => retake.current.desfazerMeta());
  await passar(1000);
  expect(retake.current.painel?.meta).toBeNull();
});

it.each([
  ['no ritmo das partidas', buscando(3), 3000],
  ['sem passar de uma a cada 2 s', buscando(0.05), 2000],
  ['ao menos a cada 5 s', buscando(60), 5000],
  ['enquanto as partidas novas chegam', atualizando, 2000],
  ['a cada 45 s com a fonte fora do ar', foraDoAr, 45_000],
  ['a cada 45 s com relatório e a fonte fora do ar', prontaForaDoAr, 45_000],
])('consulta de novo %s', async (_, inicial, espera) => {
  const { fonte } = await montar(inicial);
  await passar(espera - 1);
  expect(fonte.consultar).not.toHaveBeenCalled();
  await passar(1);
  expect(fonte.consultar).toHaveBeenCalledTimes(1);
  await passar(espera);
  expect(fonte.consultar).toHaveBeenCalledTimes(2);
});

it('com tudo em dia, não consulta sozinho', async () => {
  const { fonte } = await montar(pronta);
  await passar(120_000);
  expect(fonte.consultar).not.toHaveBeenCalled();
});

it('buscar partidas novas acompanha a busca, e a recusa vem com a mensagem do servidor', async () => {
  const { fonte, retake } = await montar(pronta);
  expect(await act(() => retake.current.atualizar())).toBeNull();
  await passar(2000);
  expect(fonte.consultar).toHaveBeenCalledTimes(1);

  fonte.atualizar.mockRejectedValueOnce(new Recusada('atualizadoAgora', 'Daqui a 3 minutos.'));
  expect(await act(() => retake.current.atualizar())).toBe('Daqui a 3 minutos.');
  expect(retake.current.painel).toBe(pronta);
});

it.each(['consultar', 'atualizar'] as const)('sem autorização ao %s, esquece a conta e guarda o motivo', async acao => {
  const { fonte, retake } = await montar(pronta);
  fonte[acao].mockRejectedValueOnce(new Recusada('semAutorizacao', 'Marque de novo.'));
  await act(() => retake.current[acao]().then(() => {}));
  expect(retake.current.conta).toBeNull();
  expect(retake.current.painel).toBeNull();
  expect(retake.current.perdida).toEqual({ conta: 'Antiga#0001', mensagem: 'Marque de novo.' });
  await passar(120_000);
  expect(fonte.consultar.mock.calls.length).toBeLessThanOrEqual(1);
});
