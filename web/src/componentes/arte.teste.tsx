// O que a arte da Riot faz na tela, e que sem ela a página continua inteira.
import { fireEvent, render, screen, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { beforeEach, expect, it, vi } from 'vitest';
import { oitoPartidas } from '../dados/exemplos/estados';
import { completo } from '../dados/exemplos/relatorio';
import { Corpo } from './Corpo';
import { Rodape } from './Rodape';
import { Rosto } from './Rosto';

const pasta = vi.hoisted(() => ({ vazia: false }));

// Endereços inventados: estes testes valem com ou sem a pasta da arte.
vi.mock('./arte', () => ({
  retratoDe: (nome: string) => (pasta.vazia || nome === 'Zzyzx' ? undefined : `/${nome}.webp`),
  imagemDaArma: (nome: string) => (pasta.vazia ? undefined : `/${nome}.webp`),
  get temArte() {
    return !pasta.vazia;
  },
}));

beforeEach(() => {
  pasta.vazia = false;
});

it.each([
  ['agente que ainda não existe', 'Zzyzx', 'Zz'],
  ['partida sem o nome do agente', null, ''],
])('%s vira silhueta', (_, agente, letras) => {
  const { container } = render(<Rosto agente={agente} />);
  expect(container.querySelector('img')).toBeNull();
  expect(container.querySelector('svg text')?.textContent).toBe(letras);
});

it('retrato que não carrega também vira silhueta', () => {
  const { container } = render(<Rosto agente="Yoru" />);
  fireEvent.error(container.querySelector('img') as HTMLImageElement);
  expect(container.querySelector('img')).toBeNull();
  expect(container.querySelector('svg text')?.textContent).toBe('Yo');
});

it('o retrato que falhou não esconde o do agente seguinte no mesmo lugar', () => {
  const { container, rerender } = render(<Rosto agente="Yoru" />);
  fireEvent.error(container.querySelector('img') as HTMLImageElement);
  rerender(<Rosto agente="Jett" />);
  expect(container.querySelector('img')).toHaveAttribute('src', '/Jett.webp');
});

it('as imagens só ilustram, reservam o lugar e só baixam perto da tela', () => {
  const { container } = render(<Corpo relatorio={completo}>.</Corpo>);
  const imagens = [...container.querySelectorAll('img')];
  expect(imagens.length).toBeGreaterThan(completo.melhorArma.armas.length);
  for (const imagem of imagens) {
    expect(imagem).toHaveAttribute('alt', '');
    expect(imagem).toHaveAttribute('loading', 'lazy');
    expect(imagem).toHaveAttribute('width');
    expect(imagem).toHaveAttribute('height');
  }
});

it('com as imagens, os créditos dizem de onde elas vêm', async () => {
  render(<Rodape conta={null} relatorio={null} ocupado={false} aoApagar={async () => {}} />);
  await userEvent.click(screen.getByRole('button', { name: 'Créditos' }));
  expect(screen.getByRole('dialog')).toHaveTextContent(/Retratos.*Public Content Catalog/);
});

it('sem nenhuma imagem, a página diz o mesmo e os créditos não falam delas', async () => {
  pasta.vazia = true;
  const relatorio = { ...completo, ultimaSessao: { ...completo.ultimaSessao, partidas: oitoPartidas } };
  const { container } = render(
    <>
      <Corpo relatorio={relatorio}>.</Corpo>
      <Rodape conta={null} relatorio={relatorio} ocupado={false} aoApagar={async () => {}} />
    </>,
  );
  expect(container.querySelector('img')).toBeNull();
  const sessao = within(screen.getByRole('region', { name: 'Última sessão' }));
  expect(sessao.getAllByRole('listitem')).toHaveLength(8);
  for (const { arma } of completo.melhorArma.armas) expect(screen.getByRole('button', { name: arma })).toBeVisible();
  await userEvent.click(screen.getByRole('button', { name: 'Créditos' }));
  expect(screen.getByRole('dialog')).not.toHaveTextContent('Retratos');
  expect(screen.getByRole('dialog')).toHaveTextContent('Barlow');
});
