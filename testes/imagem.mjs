// Prova a imagem como ela roda no servidor: 384 MB, um processador, sem root e com um volume em /data. Dois jogadores de 200
// partidas ao mesmo tempo, reinício no meio da busca e troca do contêiner. As partidas vêm da HenrikDev de mentira.
// Uso, na raiz: dotnet build testes/Retake.DeMentira -c Release && docker build -t retake . && node testes/imagem.mjs retake
import assert from 'node:assert/strict';
import { execFileSync, spawnSync } from 'node:child_process';
import { mkdtempSync, rmSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join, resolve } from 'node:path';
import { setTimeout as esperar } from 'node:timers/promises';

const IMAGEM = process.argv[2] ?? 'retake';
const PORTA = process.env.PORTA ?? '3285';
const SITE = 'retake-prova';
const FALSA = 'retake-prova-henrik';
const MEMORIA_MB = 384;
// Com o teto de heap do Dockerfile, sobra um terço. Sem ele, um quarto ou menos.
const FOLGA = 0.3;
const CONTAS = ['Exemplo Um#0001', 'Exemplo Dois#0002'];
const CHAVE = 'chave-de-mentira';
const ALPINE = 'mirror.gcr.io/library/alpine:3';

// Tudo o que pode haver ao lado do programa. O que é novo e legítimo entra aqui: a imagem é pública, e publicar não tem volta.
const PERMITIDOS = [
  /^app\/Retake\.(Api|Analise|HenrikDev)\.dll$/,
  /^app\/Retake\.Api(\.(deps|runtimeconfig|staticwebassets\.endpoints)\.json)?$/,
  /^app\/web\.config$/,
  /^app\/wwwroot\/(index\.html|icone\.svg)$/,
  /^app\/wwwroot\/assets\/[\w-]+\.(js|css|woff2)$/,
  /^app\/wwwroot\/licencas\/OFL-\w+\.txt$/,
];

const docker = (...args) =>
  execFileSync('docker', args, { encoding: 'utf8', stdio: ['ignore', 'pipe', 'pipe'], maxBuffer: 1e8 }).trim();

// O site usa a rede da HenrikDev de mentira, que só escuta em localhost. É ela que publica a porta.
function subirFalsa() {
  const programa = resolve('testes/Retake.DeMentira/bin/Release/net10.0');
  docker('run', '-d', '--name', FALSA, '-p', `127.0.0.1:${PORTA}:8080`, '-v', `${programa}:/falsa:ro`,
    '--entrypoint', 'dotnet', IMAGEM, '/falsa/Retake.DeMentira.dll', '13294');
}

function subirSite() {
  docker('run', '-d', '--name', SITE, '--network', `container:${FALSA}`, '--memory', `${MEMORIA_MB}m`, '--cpus', '1',
    '--security-opt', 'no-new-privileges:true', '-v', `${SITE}:/data`, '-e', 'TRUST_PROXY=1', '-e', `HENRIK_API_KEY=${CHAVE}`,
    '-e', 'HENRIK_API_URL=http://127.0.0.1:13294', '-e', 'CONSULTAS_POR_MINUTO=1000', IMAGEM);
}

async function esperarSaude() {
  const comeco = Date.now();
  while (Date.now() - comeco < 10_000) {
    const resposta = await fetch(`http://127.0.0.1:${PORTA}/saude`).catch(() => null);
    if (resposta?.ok) return Date.now() - comeco;
    await esperar(100);
  }
  throw new Error(`/saude não respondeu em 10 s:\n${docker('logs', SITE)}`);
}

function abrirNavegador(ip) {
  let cookie = '';
  return async (rota, corpo) => {
    const resposta = await fetch(`http://127.0.0.1:${PORTA}/api${rota}`, {
      method: 'POST',
      body: JSON.stringify(corpo),
      headers: { 'content-type': 'application/json', 'x-forwarded-for': ip, 'x-forwarded-proto': 'https', cookie },
    });
    cookie = resposta.headers.getSetCookie()[0]?.split(';')[0] ?? cookie;
    const texto = await resposta.text();
    assert.ok(resposta.ok, `${rota} respondeu ${resposta.status}: ${texto}`);
    return texto && JSON.parse(texto);
  };
}

async function acompanhar(ate) {
  const limite = Date.now() + 150_000;
  while (Date.now() < limite) {
    const paineis = await Promise.all(CONTAS.map((conta, i) => navegadores[i]('/painel', { conta })));
    if (paineis.every(ate)) return paineis;
    await esperar(300);
  }
  throw new Error(`a busca não chegou lá:\n${docker('logs', SITE)}`);
}

/** O maior uso desde que o contêiner subiu, contado pelo próprio Linux. */
function lerPico() {
  const id = docker('inspect', '-f', '{{.Id}}', SITE);
  const bytes = docker('run', '--rm', '--cgroupns', 'host', '-v', '/sys/fs/cgroup:/cg:ro', ALPINE,
    'sh', '-c', `cat "$(find /cg -type d -name '*${id}*' | head -n 1)/memory.peak"`);
  return Math.round(Number(bytes) / 1024 / 1024);
}

function conferirConteudo() {
  const pasta = mkdtempSync(join(tmpdir(), 'retake-imagem-'));
  let lista;
  try {
    docker('create', '--name', SITE, IMAGEM);
    docker('export', '-o', join(pasta, 'imagem.tar'), SITE);
    lista = execFileSync('tar', ['-tf', 'imagem.tar'], { cwd: pasta, encoding: 'utf8', maxBuffer: 1e8 }).split(/\r?\n/);
  } finally {
    docker('rm', '-f', SITE);
    rmSync(pasta, { recursive: true, force: true });
  }

  const nossos = lista.filter((a) => /^(app|data)\/./.test(a) && !a.endsWith('/'));
  const estranhos = nossos.filter((a) => !PERMITIDOS.some((p) => p.test(a)));
  const deFora = lista.filter((a) => /(^|\/)\.env|DeMentira|dotnet\/sdk\/./.test(a));
  assert.deepEqual([...estranhos, ...deFora], [], 'há arquivo que não devia estar na imagem');
  assert.ok(lista.includes('app/wwwroot/index.html'), 'faltam as telas');
  assert.equal(docker('image', 'inspect', '-f', '{{.Config.User}}', IMAGEM), '1000:1000');
}

function limpar() {
  spawnSync('docker', ['rm', '-f', SITE, FALSA]);
  spawnSync('docker', ['volume', 'rm', '-f', SITE]);
}

const navegadores = CONTAS.map((_, i) => abrirNavegador(`10.0.0.${i + 1}`));
const baixadas = (painel) => painel.consulta.progresso?.baixadas ?? 0;
const pronto = ({ consulta }) => consulta.situacao === 'pronta' && !consulta.atualizacao.emAndamento;

limpar();
try {
  // Baixada no meio da busca, ela daria tempo de a busca acabar antes do reinício
  docker('pull', ALPINE);
  conferirConteudo();
  subirFalsa();
  subirSite();
  console.log(`/saude em ${await esperarSaude()} ms`);

  await Promise.all(CONTAS.map((conta, i) => navegadores[i]('/analisar', { conta, autorizo: true })));
  const antes = await acompanhar((p) => baixadas(p) >= 60);
  // O reinício zera a conta do Linux
  const picoAntes = lerPico();
  docker('restart', SITE);
  await esperarSaude();
  const depois = await acompanhar(() => true);
  depois.forEach((p, i) => assert.ok(baixadas(p) >= baixadas(antes[i]), 'o reinício perdeu partidas'));

  const finais = await acompanhar(pronto);
  for (const { consulta } of finais) {
    assert.equal(consulta.relatorio.amostra.partidas, 200);
    assert.ok(consulta.relatorio.consertar.length > 0, 'relatório sem conselho');
  }
  const pico = Math.max(picoAntes, lerPico());
  console.log(`pico de ${pico} MB, folga de ${Math.round(100 * (1 - pico / MEMORIA_MB))}%`);
  assert.ok(pico <= MEMORIA_MB * (1 - FOLGA), 'a folga de memória passou do limite');

  const [{ consulta }] = finais;
  await navegadores[0]('/meta', { conta: CONTAS[0], pontoId: consulta.relatorio.consertar[0].id });

  const log = docker('logs', SITE) + spawnSync('docker', ['logs', SITE], { encoding: 'utf8' }).stderr;
  assert.doesNotMatch(log, /fail:|crit:|Exception/);
  assert.doesNotMatch(log, new RegExp([...CONTAS.map((c) => c.split('#')[0]), CHAVE].join('|'), 'i'), 'o log tem nick ou chave');

  docker('stop', SITE);
  assert.equal(docker('inspect', '-f', '{{.State.ExitCode}}', SITE), '0');
  docker('rm', SITE);
  subirSite();
  await esperarSaude();
  const painel = await navegadores[0]('/painel', { conta: CONTAS[0] });
  assert.deepEqual(painel.consulta.relatorio, consulta.relatorio);
  assert.ok(painel.meta, 'a meta não sobreviveu à troca do contêiner');
  console.log('busca, reinício, meta e troca do contêiner: tudo certo');
} finally {
  limpar();
}
