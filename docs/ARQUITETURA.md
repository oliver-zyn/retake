# Arquitetura

O que há no repositório, como o site busca e guarda as partidas e como ele vai para o ar. A conta em si está em
[ALGORITMO.md](ALGORITMO.md), e as telas, no [README delas](../web/README.md).

## Projetos

| Projeto | Papel |
| --- | --- |
| `Retake.Analise` | domínio e contas, sem rede, disco nem relógio |
| `Retake.HenrikDev` | busca as partidas, dentro do limite da API, e traduz o JSON para o domínio |
| `Retake.Api` | o site: fila de busca, arquivos, limites, API e telas |
| `Retake.Terminal` | lê uma pasta e imprime o relatório |
| `Retake.DeMentira` | nos testes, inventa partidas e faz o papel da HenrikDev |
| `web` | as telas, em React |

## As contas

- **Saldo** é quanto as kills e a morte do jogador mexeram na chance de o time vencer o round. A chance vem de uma tabela
  por estado (vivos de cada lado e spike plantada), tirada das próprias partidas. Nas telas ele sai em rounds a cada dez
  partidas, com a média de rounds por partida do próprio jogador.
- **A margem de 95%** sorteia partidas inteiras, porque os rounds da mesma partida não são independentes. A semente é
  fixa: a mesma entrada dá sempre a mesma saída.
- **O HS% por arma** conta como o Tracker: dos tiros que acertaram quem o jogador matou com a arma, quantos foram na
  cabeça. O jogo não diz de que arma saiu cada tiro, só de que arma foi a kill. A média é a dos
  desconhecidos que estavam no mesmo elo. O HS% geral conta todos os tiros. Quanto
  vale em rounds um ponto de mira sai de todos os tiros dos rounds com Vandal, Phantom, Guardian ou Sheriff: olhar só quem
  morreu esconderia os duelos perdidos.
- **Quem joga junto** é quem está em 5% das partidas ou mais, com o mínimo de três. Fica fora da régua do elo e da do
  agente, que pedem dez pessoas diferentes. Sem elas, a do agente passa para a função, e a do elo, para os outros nove, e o
  relatório diz isso. Nos outros nove da partida entra todo mundo.
- **O relatório** segue um contrato com as telas, `web/src/dados/contrato.ts`. Um teste compara o JSON com ele, campo a campo.
- **As partidas são somadas uma vez só.** `Historico.Analisar(filtro)` refaz valores, réguas e margens com qualquer
  subconjunto delas.

```csharp
var historico = Historico.Criar(partidas, jogador);

var tudo = historico.Analisar();
var recentes = historico.Analisar(p => p.Inicio >= corte);

var relatorio = Conselheiro.Relatar(historico, TimeZoneInfo.Local);
var json = RelatorioEmJson.Escrever(relatorio);

var primeira = tudo.Medicao(Metricas.Saldo, Recorte.NaSessao(1));
Console.WriteLine(primeira?.ContraSiMesmo?.Diferenca);
```

## Configuração

O [`.env.example`](../.env.example) lista o que dá para mudar: pasta dos dados, porta, proxy, fuso e limites. Variável de ambiente vale mais
que o `.env`.

Para ver o site sem chave nem jogador de verdade, suba a HenrikDev de mentira e aponte o site para ela, com
`HENRIK_API_URL=http://localhost:13294` e `HENRIK_API_KEY=chave-de-mentira`. Os nicks que ela conhece estão no começo do
[`Program.cs`](../testes/Retake.DeMentira/Program.cs) dela.

```bash
dotnet run -c Release --project testes/Retake.DeMentira
```

## O que fica guardado

Tudo fica em `dados/`, sem banco: uma pasta por jogador, com nome que não diz quem ele é. Dentro dela, as partidas
comprimidas, o último relatório e a ficha, com o nick, a tag, o id, quem autorizou e em que pé está a busca. Nick, tag, id e
IP não vão para o log, e o nick não aparece em endereço nenhum do site. "Apagar meus dados" tira tudo. Quem passa 30 dias
sem voltar sai do disco. Se o disco chega ao teto, um jogador novo toma o lugar de quem só veio uma vez e há mais tempo ou, sem ninguém assim, de quem voltou e não aparece há uma semana. Quem veio no
último dia não sai.

## Como a busca funciona

- **Uma fila para todos.** A chave grátis dá 30 consultas por minuto, e uma página de partidas pode gastar mais de uma.
  Quem manda é o que a API diz que ainda sobra. Na fila cada jogador faz uma página por vez, então quem voltou por uma
  partida nova não espera as 200 de outro.
- **Até 200 ranked.** Só ranked: trazer os outros modos dobraria as consultas. O efeito é que a primeira ranked depois de
  um DM ou de uma unrated conta como primeira da sessão.
- **Continua de onde parou** depois de reiniciar, e quem volta baixa só o que há de novo.
- **A análise roda à parte**, uma por vez, sem segurar a busca nem as respostas. Com 200 partidas e um processador, leva
  de 3 a 7 segundos, já com os cortes do filtro, e o processo chega a uns 230 MB.
- **O site é aberto, sem senha.** Os limites por IP, por jogador, da fila e do disco é que o protegem. Cada recusa diz na
  tela o que houve e quando tentar de novo.

`GET /saude` responde 200 sem depender da HenrikDev.

## Rodar no terminal

Precisa de uma pasta com partidas em JSON, uma por arquivo, no formato v4 da HenrikDev.

```bash
dotnet run -c Release --project src/Retake.Terminal -- <pasta> --conta <conta.json>
```

O arquivo da conta é um JSON com o campo `puuid` do jogador. No lugar dele, vale a variável de ambiente `RETAKE_PUUID`.
O id nunca é argumento nem aparece na saída.

| Opção | O que faz |
| --- | --- |
| `--json <arquivo>` | grava também o relatório em JSON |
| `--ultimas 20` | troca os números, as armas e os mapas pelos das últimas 20 partidas (ou 50, ou 100) |
| `--tabelas` | no lugar do relatório, todas as métricas nas três réguas |
| `--recortes ADR` | as tabelas, com essa métrica aberta por recorte (`todas` abre todas) |

Com menos de 20 partidas ranked não há relatório. De 20 a 99 saem os números e os pontos fortes; os conselhos começam
em 100. A partida cujos rounds não batem com o placar fica de fora, com aviso.

## Publicar

Cada merge na `main` publica o site. O `deploy.yml` roda os testes da API, das telas e da imagem, manda a imagem
para `ghcr.io/oliver-zyn/retake` e pede ao servidor, por SSH, que troque de versão. Se a nova não responder em `/saude`, o
servidor volta para a anterior. Para desfazer uma versão ruim, reverta o commit na `main`.

A imagem é pública: só entra nela o que o `.dockerignore` libera. A chave da HenrikDev fica no `.env` do servidor.

O contêiner escuta em `PORT` (8080), guarda tudo em `/data` e roda com o usuário 1000, que precisa ser o dono dessa pasta.
Ele foi medido com 384 MB e um processador. Para conferir isso no Docker local, com partidas de mentira:

```bash
dotnet build testes/Retake.DeMentira -c Release
docker build -t retake .
node testes/imagem.mjs retake
```
