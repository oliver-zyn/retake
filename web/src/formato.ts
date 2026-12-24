import type { Margem, Relatorio, Unidade } from './dados/contrato';

const CASAS: Record<Unidade, number> = { saldo: 1, porcento: 1, porRound: 2, inteiro: 0, razao: 2 };

function numero(v: number, casas: number, sinal: 'auto' | 'exceptZero'): string {
  const formato = new Intl.NumberFormat('pt-BR', {
    minimumFractionDigits: casas,
    maximumFractionDigits: casas,
    signDisplay: sinal === 'auto' ? 'negative' : sinal,
  });
  return formato.format(v).replace('-', '−');
}

/** Saldo sempre leva sinal: é uma diferença por natureza. */
export function valor(v: number, unidade: Unidade): string {
  const texto = numero(v, CASAS[unidade], unidade === 'saldo' ? 'exceptZero' : 'auto');
  return unidade === 'porcento' ? `${texto}%` : texto;
}

/** Para os números grandes: 21% em vez de 21,3%. */
export function valorCurto(v: number, unidade: Unidade): string {
  return unidade === 'porcento' ? `${numero(v, 0, 'auto')}%` : valor(v, unidade);
}

export function diferenca(v: number, unidade: Unidade): string {
  return numero(v, CASAS[unidade], 'exceptZero');
}

export function margemDaDiferenca([menor, maior]: Margem, unidade: Unidade): string {
  return `de ${diferenca(menor, unidade)} a ${diferenca(maior, unidade)}`;
}

export function margemDoValor([menor, maior]: Margem, unidade: Unidade): string {
  return `de ${valor(menor, unidade)} a ${valor(maior, unidade)}`;
}

/** Meta redonda fica sem casas: "+2", e não "+2,0". */
export function alvo(v: number, unidade: Unidade): string {
  const casas = Number.isInteger(v) ? 0 : CASAS[unidade];
  const texto = numero(v, casas, unidade === 'saldo' ? 'exceptZero' : 'auto');
  return unidade === 'porcento' ? `${texto}%` : texto;
}

export function inteiro(v: number): string {
  return numero(v, 0, 'auto');
}

export function contagem(n: number, singular: string, plural: string): string {
  return `${inteiro(n)} ${n === 1 ? singular : plural}`;
}

export const partidas = (n: number) => contagem(n, 'partida', 'partidas');

export function dia(iso: string): string {
  return new Intl.DateTimeFormat('pt-BR', { day: '2-digit', month: '2-digit' }).format(new Date(iso));
}

export function hora(iso: string): string {
  return new Intl.DateTimeFormat('pt-BR', { hour: '2-digit', minute: '2-digit' }).format(new Date(iso));
}

const diaComAno = (iso: string) =>
  new Intl.DateTimeFormat('pt-BR', { day: '2-digit', month: '2-digit', year: 'numeric' }).format(new Date(iso));

export function periodo(de: string, ate: string): string {
  const mesmoAno = new Date(de).getFullYear() === new Date(ate).getFullYear();
  return `de ${mesmoAno ? dia(de) : diaComAno(de)} a ${diaComAno(ate)}`;
}

const inicioDoDia = (d: Date) => new Date(d.getFullYear(), d.getMonth(), d.getDate()).getTime();

const diasAtras = (iso: string, agora: Date) =>
  Math.round((inicioDoDia(agora) - inicioDoDia(new Date(iso))) / 86_400_000);

/** "as 21:40", "ontem, às 21:40" ou "20/12, às 21:40", para vir depois de "desde". */
export function desdeQuando(iso: string, agora = new Date()): string {
  return diasAtras(iso, agora) === 0 ? `as ${hora(iso)}` : quando(iso, agora);
}

/** "hoje, às 21:40", "ontem, às 21:40" ou "20/12, às 21:40". */
export function quando(iso: string, agora = new Date()): string {
  const dias = diasAtras(iso, agora);
  return `${dias === 0 ? 'hoje' : dias === 1 ? 'ontem' : dia(iso)}, às ${hora(iso)}`;
}

/** "de hoje", "de ontem" ou "de 21/12". */
export function deQuando(iso: string, agora = new Date()): string {
  const dias = diasAtras(iso, agora);
  if (dias === 0) return 'de hoje';
  return dias === 1 ? 'de ontem' : `de ${dia(iso)}`;
}

/** "Platinum 2 a Diamond 1", "Ascendant 1 a 3" ou só um, quando não mudou. */
export function elos({ eloMenor, eloMaior }: Pick<Relatorio['amostra'], 'eloMenor' | 'eloMaior'>): string {
  if (eloMenor === eloMaior) return eloMaior;
  const [faixaMenor, faixaMaior] = [eloMenor, eloMaior].map(elo => elo.replace(/ \d+$/, ''));
  return faixaMenor === faixaMaior
    ? `${eloMenor} a ${eloMaior.slice(eloMaior.lastIndexOf(' ') + 1)}`
    : `${eloMenor} a ${eloMaior}`;
}

export function duracao(segundos: number): string {
  const minutos = Math.round(segundos / 60);
  return minutos < 1 ? 'menos de 1\u00a0min' : `uns ${minutos}\u00a0min`;
}
