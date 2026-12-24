# Retake

Analisa suas partidas ranked de Valorant e diz o que mudar primeiro, com a prova de cada ponto.

Rastreadores mostram números; o Retake pergunta se o número quer dizer alguma coisa. Cada métrica é comparada em três
réguas, com margem de erro:

1. **a partida:** os outros nove que estavam nela;
2. **o agente:** quem joga com o mesmo agente ou, sem amostra, na mesma função;
3. **você mesmo:** um recorte (mapa, lado, agente, posição na sessão, placar, pistol) contra o resto do seu jogo.

Uma régua só engana. Usar menos habilidades que os outros parece defeito até a comparação ser com quem joga o mesmo
agente.

O que resiste vira um relatório: até três pontos a consertar, com treino e meta, até quatro a manter, os números
principais, o HS% por arma e as vitórias por mapa.

## Rodar

Precisa do [SDK do .NET 10](https://dotnet.microsoft.com/download) e de uma pasta com partidas em JSON, uma por arquivo,
no formato v4 da [HenrikDev](https://docs.henrikdev.xyz).

```bash
dotnet run -c Release --project src/Retake.Terminal -- <pasta> --conta <conta.json>
```

O arquivo da conta é um JSON com o campo `puuid` do jogador. No lugar dele, vale a variável de ambiente `RETAKE_PUUID`.
O id nunca é argumento nem aparece na saída.

| Opção | O que faz |
| --- | --- |
| `--json <arquivo>` | grava também o relatório em JSON |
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
   outras pausas e a mesma faixa de horário. O que cai não aparece no relatório.
4. **Certeza.** Alta só para o que resistiu a tudo. Média quando alguma tentativa não fechou, com chance de sorte de até
   10%. Acima disso, sobra no máximo um "fique de olho".
5. **Ordem.** Rounds perdidos a cada cem, pesados pela certeza. Pontos que contam a mesma história viram um só, o da
   causa provável; se ela explica menos da metade do custo, vale o que custa mais. Também viram um os dois lados do mesmo
   achado: quem só joga com dois agentes não ouve "escolha um" e "largue o outro".

"Nada a consertar" é uma resposta. Em partidas inventadas sem defeito nenhum, conselho de certeza alta aparece em menos
de 5% dos históricos; com um defeito plantado, ele vai para o primeiro lugar. Os testes conferem as duas coisas.

A causa é sempre um palpite: os números mostram onde se perde, não por quê.

## Testar

```bash
dotnet test
dotnet format --verify-no-changes
```

Os testes usam partidas fabricadas. Dado de jogador de verdade não entra no repositório.

## Como funciona

| Projeto | Papel |
| --- | --- |
| `Retake.Analise` | domínio e contas, sem rede, disco nem relógio |
| `Retake.HenrikDev` | traduz o JSON da API para o domínio |
| `Retake.Terminal` | lê uma pasta e imprime o relatório |

- **Saldo** é quanto as kills e a morte do jogador mexeram na chance de o time vencer o round. A chance vem de uma tabela
  por estado (vivos de cada lado e spike plantada), tirada das próprias partidas. Saldo de 0,02 são dois rounds a cada
  cem.
- **A margem de 95%** sorteia partidas inteiras, porque os rounds da mesma partida não são independentes. A semente é
  fixa: a mesma entrada dá sempre a mesma saída.
- **O HS% por arma** usa a arma da compra, porque o jogo não diz de que arma saiu cada tiro. O round em que o jogador
  matou com outra sai da conta. A média é a de quem estava no mesmo elo. Contam todos os tiros que acertaram; o Tracker,
  por arma, só conta os dados em quem o jogador matou, e por isso mostra um HS% maior.
- **O relatório** segue um contrato com as telas, `contrato.ts`. Um teste compara o JSON com ele, campo a campo.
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
