# Retake

Analisa suas partidas ranked de Valorant e diz o que mudar primeiro, com a prova de cada ponto.

**No ar:** https://retake.oliverzyn.com

![Relatório de exemplo, com o jogador inventado Exemplo#0000](docs/demo.webp)

Rastreadores mostram números; o Retake pergunta se o número quer dizer alguma coisa. Há três réguas, todas com margem de
erro:

1. **a partida:** os outros nove que estavam nela;
2. **o agente:** quem joga com o mesmo agente ou, sem amostra, na mesma função;
3. **você mesmo:** um mapa, lado, agente ou momento da sessão contra o resto do seu jogo.

Antes de virar conselho, o achado passa por tentativas de derrubá-lo: ele se repete na metade antiga e na nova das
partidas? É por causa do agente? Pode ser sorte? O que cai não aparece, o que sobra diz o quanto é certo, e "nada a
consertar" é uma resposta.

## Funcionalidades

- Até três pontos a consertar, com treino, e até quatro a manter.
- A última sessão no alto, partida por partida, com quem ganhou cada round.
- Números principais, duelos e HS% de cada arma, se você ganha mais de perto ou de longe e vitórias por mapa.
- Cada ponto e cada número abre com a frase inteira, o quanto ele é certo e um exemplo feito do seu.
- Lugares do mapa em que você morre fora do normal, com o desenho das mortes ali.
- Filtro das últimas 100, 50 ou 20 partidas, ao lado dos números de sempre, com o que melhorou ou piorou.
- Sem cadastro nem senha; "Apagar meus dados" tira tudo do disco.

## Stack

- .NET 10 e C#, com ASP.NET Core na API
- React 19, TypeScript e Vite nas telas, sem biblioteca de componentes nem de gráfico
- Partidas da [HenrikDev](https://docs.henrikdev.xyz), guardadas em arquivos, sem banco
- xUnit, Vitest e Playwright
- Docker e GitHub Actions

## Como rodar

Precisa do [SDK do .NET 10](https://dotnet.microsoft.com/download), do [Node 24](https://nodejs.org) e de uma chave
grátis da HenrikDev.

```bash
cp .env.example .env   # e escreva a chave em HENRIK_API_KEY
dotnet run -c Release --project src/Retake.Api
```

O comando constrói as telas quando elas mudaram e abre tudo em <http://localhost:3284>. Escreva um nick: as partidas
chegam aos poucos, os primeiros números aparecem com 20 e os conselhos com 100. Sem a chave o site abre com a busca
desligada, e quem já tem relatório continua a vê-lo.

Para ver o site sem chave nem jogador de verdade, suba a HenrikDev de mentira em um terminal:

```bash
dotnet run -c Release --project testes/Retake.DeMentira
```

Em outro, aponte o site para ela e procure `Exemplo#0000`:

```bash
HENRIK_API_URL=http://localhost:13294 HENRIK_API_KEY=chave-de-mentira dotnet run -c Release --project src/Retake.Api
```

Essa linha é para bash. No PowerShell, defina antes `$env:HENRIK_API_URL` e `$env:HENRIK_API_KEY`. Os outros nicks que a
de mentira conhece estão no começo do [`Program.cs`](testes/Retake.DeMentira/Program.cs) dela, e as outras opções do site,
no [`.env.example`](.env.example).

Também dá para [ler uma pasta de partidas no terminal](docs/ARQUITETURA.md#rodar-no-terminal).

## Testes

```bash
dotnet test
dotnet format --verify-no-changes
```

Os testes usam partidas fabricadas e a HenrikDev de mentira; nenhum chama a de verdade. Dado de jogador de verdade não
entra no repositório. Os das telas, e os que abrem o navegador, estão no [README delas](web/README.md#conferir).

## Publicar

Cada merge na `main` testa, monta a imagem Docker e publica em <https://retake.oliverzyn.com>. Imagem, contêiner e volta
de versão em [docs/ARQUITETURA.md](docs/ARQUITETURA.md#publicar).

## Documentação

- [Algoritmo](docs/ALGORITMO.md): réguas, margens, tentativas de derrubar, lugares do mapa, vereditos, duelos e filtro.
- [Arquitetura](docs/ARQUITETURA.md): projetos, o que fica guardado, busca, terminal e publicação.
- [Telas](web/README.md): desenvolvimento, estados de exemplo, testes e arte.

## Status

No ar e em desenvolvimento.

---

Projeto pessoal, sem vínculo com a Riot Games nem endosso dela.
