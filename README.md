# Retake

Analisa suas partidas ranked de Valorant e diz o que mudar primeiro, com a prova de cada ponto.

No ar em <https://retake.oliverzyn.com>.

Rastreadores mostram números; o Retake pergunta se o número quer dizer alguma coisa. Cada métrica é comparada em três
réguas, com margem de erro:

1. **a partida:** os outros nove que estavam nela;
2. **o agente:** quem joga com o mesmo agente ou, sem amostra, na mesma função;
3. **você mesmo:** um recorte (mapa, lado, agente, posição na sessão, placar, pistol) contra o resto do seu jogo.

Contra o agente e contra o elo só valem desconhecidos: quem joga sempre com você pesaria em todas as partidas, e a média
seria a dele.

Uma régua só engana. Usar menos habilidades que os outros parece defeito até a comparação ser com quem joga o mesmo
agente.

O que resiste vira um relatório: até três pontos a consertar, com treino, até quatro a manter, os números principais,
os duelos e o HS% de cada arma, se você ganha mais de perto ou de longe e as vitórias por mapa. No alto fica a última
sessão, partida por partida, com quem ganhou cada round. Cada ponto e cada número abre com a frase inteira, o quanto ele é
certo e um exemplo feito do seu. Quando há um lugar do mapa em que você morre fora do normal, ele aparece com o
desenho das mortes ali. Um filtro mostra esses números só nas últimas 100, 50 ou 20 partidas, ao lado dos de sempre, e
diz o que melhorou ou piorou.

## Rodar o site

Precisa do [SDK do .NET 10](https://dotnet.microsoft.com/download), do [Node 24](https://nodejs.org) e de uma chave
grátis da [HenrikDev](https://docs.henrikdev.xyz), de onde vêm as partidas.

```bash
cp .env.example .env   # e escreva a chave em HENRIK_API_KEY
dotnet run -c Release --project src/Retake.Api
```

O comando constrói as telas quando elas mudaram e abre tudo em <http://localhost:3284>. Escreva um nick: as partidas
chegam aos poucos, os primeiros números aparecem com 20 e os conselhos com 100. Sem a chave o site abre com a busca
desligada, e quem já tem relatório continua a vê-lo.

O `.env.example` lista o que dá para mudar: pasta dos dados, porta, proxy, fuso e limites. Variável de ambiente vale mais
que o `.env`.

Para ver o site sem chave nem jogador de verdade, suba a HenrikDev de mentira e aponte o site para ela, com
`HENRIK_API_URL=http://localhost:13294` e `HENRIK_API_KEY=chave-de-mentira`. Os nicks que ela conhece estão no começo do
`Program.cs` dela.

```bash
dotnet run -c Release --project testes/Retake.DeMentira
```

### O que fica guardado

Tudo fica em `dados/`, sem banco: uma pasta por jogador, com nome que não diz quem ele é. Dentro dela, as partidas
comprimidas e o último relatório. Nick, tag, id e IP não vão para o log, e o nick não aparece em endereço nenhum. "Apagar
meus dados" tira tudo. Quem passa 30 dias sem voltar sai do disco. Se o disco chega ao teto, um jogador novo toma o lugar
de quem só veio uma vez e há mais tempo ou, sem ninguém assim, de quem voltou e não aparece há uma semana. Quem veio no
último dia não sai.

### Como a busca funciona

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

## Publicar

Cada merge na `main` publica em <https://retake.oliverzyn.com>. O `deploy.yml` roda os testes da API, das telas e da
imagem, manda a imagem para `ghcr.io/oliver-zyn/retake` e pede ao servidor, por SSH, que troque de versão. Se a nova não
responder em `/saude`, o servidor volta para a anterior. Para desfazer uma versão ruim, reverta o commit na `main`.

A imagem é pública, e o repositório, não: só entra nela o que o `.dockerignore` libera. A chave da HenrikDev fica no
`.env` do servidor.

O contêiner escuta em `PORT` (8080), guarda tudo em `/data` e roda com o usuário 1000, que precisa ser o dono dessa pasta.
Ele foi medido com 384 MB e um processador. Para conferir isso no Docker local, com partidas de mentira:

```bash
dotnet build testes/Retake.DeMentira -c Release
docker build -t retake .
node testes/imagem.mjs retake
```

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

## Como o algoritmo decide

1. **Candidatos.** Uma lista declara cada situação que pode virar conselho: a primeira da sessão, um agente, a FD no
   ataque, a mira com a Vandal. Cada uma traz a métrica, a régua que vale para ela e os textos. Acrescentar uma é
   declarar mais um item em `Candidatos.cs`.
2. **Margem.** Se a margem de 95% da diferença passa pelo zero, não há o que dizer.
3. **Tentativas de derrubar.** A diferença repete na metade antiga e na nova? Sobra contra quem joga com os mesmos
   agentes? Aparece embaralhando as partidas, descontado o número de candidatos testados? A da sessão enfrenta também
   outras pausas e a mesma faixa de horário. A do agente enfrenta também a fase: ele é comparado com os outros agentes nas
   mesmas dez partidas seguidas. O que cai não aparece no relatório.
4. **Certeza.** Alta só para o que resistiu a tudo. Média quando alguma tentativa não fechou, com chance de sorte de até
   10%. Acima disso, sobra no máximo um "fique de olho". O mesmo vale para o agente que quase nunca divide a época com
   outros: não dá para saber se é ele ou a fase.
5. **Ordem.** Rounds perdidos a cada dez partidas, pesados pela certeza. Pontos que contam a mesma história viram um só, o
   da causa provável; se ela explica menos da metade do custo, vale o que custa mais. Também viram um os dois lados do
   mesmo achado: quem só joga com dois agentes não ouve "escolha um" e "largue o outro".

"Nada a consertar" é uma resposta. Em partidas inventadas sem defeito nenhum, conselho de certeza alta aparece em menos
de 5% dos históricos; com um defeito plantado, ele vai para o primeiro lugar. Os testes conferem as duas coisas.

A causa é sempre um palpite: os números mostram onde se perde, não por quê.

### Os lugares para rever

Cada kill do round diz onde estava cada vivo. O nome do lugar é o do centro mais próximo em `Callouts.cs`; mapa que não
está nessa tabela fica sem lugares, e quem está a mais de 40 m de todos, como na arena da ult do Iso, não conta. Em cada
lugar, de cada lado de cada mapa, são três contas:

- **mortes:** de cada 100 kills com você ali, em quantas quem morre é você. Ir muito a um lugar não conta contra;
- **sem trade:** das suas mortes ali com aliado vivo, quantas ninguém trocou;
- **first death:** das vezes em que o round abre com você ali, em quantas o primeiro a morrer é você.

A comparação é com os desconhecidos que estiveram ali, descontado o quanto você já morre mais, ou menos, que eles no jogo
todo. Para aparecer, a diferença tem de:

1. ter até 7% de chance de sair por sorte em algum dos lugares procurados, que passam de 100;
2. ficar fora do zero na margem de 95% que sorteia partidas inteiras;
3. ir para o mesmo lado na metade antiga e na nova;
4. sobrar contra quem joga com os mesmos agentes.

A certeza é alta quando nada disso ficou no limite. Muitas vezes nenhum lugar passa, e aí a seção não existe. Em
históricos inventados de 200 partidas:

| O lugar | Quantos históricos o mostram |
| --- | --- |
| nenhum lugar ruim | 4 em 100 mostram algum |
| você morre em 24% das kills ali; os outros, em 11% | 4 em 10 |
| 28% contra 11% | 7 em 10 |
| 33% contra 11% | 9 em 10 |

O desenho sai só das posições dos jogadores nas suas partidas: os quadrados que alguém pisou viram o chão, sem dizer quem
foi. As mortes marcadas são as suas.

### O veredito de cada número

Os números e o HS% de cada arma passam pelas mesmas tentativas dos conselhos, e o veredito nunca contradiz a margem:

| Margem de 95% da diferença | O que o relatório diz |
| --- | --- |
| fora do zero, e resistiu às tentativas | acima ou abaixo da média |
| fora do zero, mas alguma tentativa derrubou | acima ou abaixo, sem certeza |
| passa pelo zero e é estreita | na média |
| passa pelo zero e é larga, ou quase sai dele | ainda não dá para dizer |

O que é estreita depende do número:

| Número | A margem é estreita quando |
| --- | --- |
| KAST | a ponta mais longe do zero fica em até 4 pontos |
| ADR e ACS | a ponta mais longe do zero fica em até 10% da média |
| os outros e as armas | cada lado vale até 15% da média |

Com mais que isso, uma diferença que se sente jogando ainda caberia nela, e "na média" seria chute. Na FD, em que menos é
melhor, as palavras são melhor e pior.

### Vandal ou Phantom?

Um duelo é uma kill com a arma ou uma morte com ela na mão, contra quem estava de arma forte. A arma na mão é a que o
jogador comprou; o round em que ele matou com outra não entra. O relatório só manda jogar de uma das duas quando a margem
da diferença não passa pelo zero. Se passa, a resposta é "tanto faz". Nada disso entra na ordem do que consertar.

A taxa de uma arma só aparece com 100 duelos. Quem tem HS% e menos duelos que isso entra na lista sem a taxa. O número
saiu de uma medição: sorteando pedaços de históricos com mais de 500 duelos, em 95% das vezes a taxa do pedaço fica, em
média, a esta distância da taxa do histórico inteiro.

| Duelos | 30 | 50 | 75 | **100** | 150 | 200 | 300 |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Erro, em pontos | 16,0 | 12,7 | 10,6 | **9,1** | 7,6 | 6,6 | 5,4 |

Com 100 o erro médio cai abaixo de dez pontos. Pedir 200 tiraria só mais dois pontos e meio, e esconderia a arma de quem joga
pouco com ela.

### De perto ou de longe?

Uma frase embaixo das armas diz se o jogador ganha mais duelos de perto, até 10 m, ou de longe, a mais de 25 m. Só entram
duelos em que os dois compraram Vandal ou Phantom, nenhum matou com outra arma no round e a kill foi com uma delas. Assim
nem eco nem Operator se passam por distância. São precisos 100 duelos em cada uma; sem isso, a frase não existe.

A distância em que ele vai pior também é candidata a conselho, comparada com a outra distância dele mesmo, e não com os
outros. Além das metades e da sorte, ela enfrenta três perguntas:

- **o agente:** entre duelos com o mesmo agente, tirando o que também muda com a distância para quem joga com ele, sobra
  diferença?
- **o lado e o mapa:** e entre duelos do mesmo lado do mesmo mapa?
- **a arma:** e entre duelos com as mesmas duas armas, a dele e a do inimigo?

O conselho de duelo contra os outros da partida pode dizer o mesmo, ou o contrário. Só um dos dois aparece, o que mais
custa. Como o dos outros conta todas as armas, quase sempre é ele: o de rifle sobra para quem está na média em uma distância
e bem acima dela na outra.

Em cem históricos inventados de 200 partidas sem diferença nenhuma, 1 recebe o conselho com certeza alta e 2 com baixa. Com
dez pontos de diferença, a conta acha 89 quando ele vai pior de perto e 87 quando vai pior de longe.

### As últimas 100, 50 ou 20

O filtro mexe nos números, nas armas e nos mapas. Os conselhos usam sempre todas as partidas: em poucas, defeito e acaso
se confundem.

- **As contas são as mesmas**, com os mesmos mínimos. O que não chega ao mínimo no corte diz que faltam partidas, sem taxa.
  O resultado é o de analisar só aquelas partidas, menos no que depende do histórico inteiro: a tabela de chances de vencer
  o round, a posição da partida na sessão e quem joga junto.
- **"Melhorou" e "piorou"** só aparecem quando a margem de 95% da diferença para todas as partidas não passa pelo zero e
  há pelo menos dez partidas fora do corte, e se a diferença aparece no número escrito, do mesmo lado. A FB e a FD são
  escritas por partida, mas comparadas por round: partida mais longa não vira piora. No resto, "igual ao de sempre". As
  últimas também estão no total, então as duas contas usam o mesmo sorteio.
- **Cada número é julgado sozinho.** Em históricos inventados sem mudança nenhuma, uns 6% dos números saem como mudança, por
  acaso. Quando só um muda, o relatório avisa que ainda pode ser acaso.
- **Os três cortes saem junto com o relatório.** Trocar de um para outro não faz pedido nenhum. Quem não tem mais partidas
  que o corte não vê a opção.

## Testar

```bash
dotnet test
dotnet format --verify-no-changes
```

Os testes usam partidas fabricadas e uma HenrikDev de mentira; nenhum chama a de verdade. Dado de jogador de verdade não
entra no repositório. Os das telas, e os que abrem o navegador, estão no [README delas](web/README.md).

## Como funciona

| Projeto | Papel |
| --- | --- |
| `Retake.Analise` | domínio e contas, sem rede, disco nem relógio |
| `Retake.HenrikDev` | busca as partidas, dentro do limite da API, e traduz o JSON para o domínio |
| `Retake.Api` | o site: fila de busca, arquivos, limites, API e telas |
| `Retake.Terminal` | lê uma pasta e imprime o relatório |
| `Retake.DeMentira` | nos testes, inventa partidas e faz o papel da HenrikDev |
| `web` | as telas, em React |

- **Saldo** é quanto as kills e a morte do jogador mexeram na chance de o time vencer o round. A chance vem de uma tabela
  por estado (vivos de cada lado e spike plantada), tirada das próprias partidas. Nas telas ele sai em rounds a cada dez
  partidas, com a média de rounds por partida do próprio jogador.
- **A margem de 95%** sorteia partidas inteiras, porque os rounds da mesma partida não são independentes. A semente é
  fixa: a mesma entrada dá sempre a mesma saída.
- **O HS% por arma** conta como o Tracker: dos tiros que acertaram quem o jogador matou com a arma, quantos foram na
  cabeça. O jogo não diz de que arma saiu cada tiro, só de que arma foi a kill. A média é a dos
  desconhecidos que estavam no mesmo elo. O HS% geral conta todos os tiros, e é dele que sai quanto vale um ponto de mira.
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

---

Projeto pessoal, sem vínculo com a Riot Games nem endosso dela.
