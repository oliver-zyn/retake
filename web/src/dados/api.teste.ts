import { afterEach, beforeEach, expect, it, vi } from 'vitest';

const responder = vi.fn<typeof fetch>();
const json = (corpo: unknown, status = 200) => new Response(JSON.stringify(corpo), { status });
const buscando = { consulta: { situacao: 'buscando', progresso: {} }, meta: null };
const recusa = (erro: string, status = 403) => json({ erro, mensagem: 'A mensagem do servidor.' }, status);

/** De novo a cada teste: a conta em uso fica no módulo. */
const abrir = async () => (await import('./api')).api;
const pedido = (n = 0) => {
  const [endereco, opcoes] = responder.mock.calls[n] ?? [];
  return { endereco, corpo: JSON.parse(String(opcoes?.body)) as unknown };
};

beforeEach(() => {
  vi.resetModules();
  vi.stubGlobal('fetch', responder.mockReset());
  localStorage.clear();
});
afterEach(() => void vi.unstubAllGlobals());

it('manda o nick no corpo, nunca no endereço, e lembra dele', async () => {
  const api = await abrir();
  responder.mockResolvedValueOnce(json(buscando)).mockResolvedValueOnce(json(buscando));
  await api.analisar('Exemplo#0000');
  await api.consultar();
  expect(pedido(0)).toEqual({ endereco: '/api/analisar', corpo: { conta: 'Exemplo#0000', autorizo: true } });
  expect(pedido(1)).toEqual({ endereco: '/api/painel', corpo: { conta: 'Exemplo#0000' } });
  expect(localStorage.getItem('retake-conta')).toBe('Exemplo#0000');
});

it('nick que não existe não é lembrado', async () => {
  const api = await abrir();
  responder.mockResolvedValueOnce(json({ consulta: { situacao: 'naoEncontrado' }, meta: null }));
  await api.analisar('Exemplo#9999');
  expect(api.contaSalva()).toBeNull();
});

it('recusa vira erro com o motivo e a mensagem', async () => {
  const api = await abrir();
  responder.mockResolvedValueOnce(recusa('filaCheia', 503));
  const erro = await api.analisar('Exemplo#0000').catch((e: unknown) => e);
  expect(erro).toMatchObject({ motivo: 'filaCheia', message: 'A mensagem do servidor.' });
});

it.each([new Response('<html>Bad gateway</html>', { status: 502 }), json({ outra: 'coisa' }, 500)])(
  'erro que não veio do Retake não vira recusa',
  async resposta => {
    const api = await abrir();
    responder.mockResolvedValueOnce(resposta);
    const erro = await api.analisar('Exemplo#0000').catch((e: unknown) => e);
    expect(erro).toBeInstanceOf(Error);
    expect(erro).not.toHaveProperty('motivo');
  },
);

it.each([
  ['semAutorizacao', null],
  ['atualizadoAgora', 'Exemplo#0000'],
])('depois de %s, a conta salva é %s', async (motivo, conta) => {
  localStorage.setItem('retake-conta', 'Exemplo#0000');
  const api = await abrir();
  responder.mockResolvedValueOnce(recusa(motivo));
  await api.atualizar().catch(() => {});
  expect(api.contaSalva()).toBe(conta);
  expect(localStorage.getItem('retake-conta')).toBe(conta);
});

it('apagar só esquece a conta depois que o servidor apagou', async () => {
  localStorage.setItem('retake-conta', 'Exemplo#0000');
  const api = await abrir();
  responder.mockRejectedValueOnce(new TypeError('rede'));
  await expect(api.apagarTudo()).rejects.toThrow('rede');
  expect(api.contaSalva()).toBe('Exemplo#0000');
  responder.mockResolvedValueOnce(new Response(null, { status: 204 }));
  await api.apagarTudo();
  expect(localStorage).toHaveLength(0);
});
