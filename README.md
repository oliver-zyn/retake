# Retake

Analisa suas partidas ranked de Valorant e diz o que mudar primeiro, com a prova de cada ponto.

Rastreadores mostram números; o Retake pergunta se o número quer dizer alguma coisa. Cada métrica é comparada em três
réguas, com margem de erro:

1. **a partida:** os outros nove que estavam nela;
2. **o agente:** quem joga com o mesmo agente ou, sem amostra, na mesma função;
3. **você mesmo:** um recorte (mapa, lado, agente, posição na sessão, placar, pistol) contra o resto do seu jogo.

Uma régua só engana. Usar menos habilidades que os outros parece defeito até a comparação ser com quem joga o mesmo
agente.

Por enquanto existe a base: ler as partidas, medir e comparar. Escolher o que consertar e escrever o conselho vem a
seguir.

## Rodar

Precisa do [SDK do .NET 10](https://dotnet.microsoft.com/download) e de uma pasta com partidas em JSON, uma por arquivo,
no formato v4 da [HenrikDev](https://docs.henrikdev.xyz).

```bash
dotnet run -c Release --project src/Retake.Terminal -- <pasta> --conta <conta.json>
```

O arquivo da conta é um JSON com o campo `puuid` do jogador. No lugar dele, vale a variável de ambiente `RETAKE_PUUID`.
O id nunca é argumento nem aparece na saída.

Os recortes saem para o saldo. Para outra métrica, `--recortes ADR`; para todas, `--recortes todas`.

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
| `Retake.Terminal` | lê uma pasta e imprime as tabelas |

- **Saldo** é quanto as kills e a morte do jogador mexeram na chance de o time vencer o round. A chance vem de uma tabela
  por estado (vivos de cada lado e spike plantada), tirada das próprias partidas. Saldo de 0,02 são dois rounds a cada
  cem.
- **A margem de 95%** sorteia partidas inteiras, porque os rounds da mesma partida não são independentes. A semente é
  fixa: a mesma entrada dá sempre a mesma saída.
- **As partidas são somadas uma vez só.** `Historico.Analisar(filtro)` refaz valores, réguas e margens com qualquer
  subconjunto delas.

```csharp
var historico = Historico.Criar(partidas, jogador);

var tudo = historico.Analisar();
var recentes = historico.Analisar(p => p.Inicio >= corte);

var primeira = tudo.Medicao(Metricas.Saldo, Recorte.NaSessao(1));
Console.WriteLine(primeira?.ContraSiMesmo?.Diferenca);
```

---

Projeto pessoal, sem vínculo com a Riot Games nem endosso dela.
