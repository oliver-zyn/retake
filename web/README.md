# Retake na web

As telas do Retake: entrada, busca, relatório e prova de cada ponto. React, Vite e TypeScript, sem
biblioteca de componentes nem de gráfico.

No site os dados vêm da API do Retake. No desenvolvimento, de exemplos inventados: nenhum deles vem de um jogador ou de
uma partida, e nenhum entra no pacote de produção.

## Rodar

Precisa do Node 24.

```bash
npm ci
npm run dev
```

Na entrada, qualquer `nick#tag` serve, e a busca de mentira leva uns 9 segundos. `Ninguem#0000` é o nick que não existe.

Com o servidor de pé em `localhost:3284`, `npm run dev:api` usa os dados dele no lugar dos exemplos.

## Abrir um estado pelo endereço

Só no `npm run dev`: junte `?estado=` ao endereço. O estado vale até recarregar a página sem ele.

| Estado                                              | Onde abrir                  | O que mostra                                  |
| --------------------------------------------------- | --------------------------- | --------------------------------------------- |
| `relatorio`                                         | `/relatorio`, `/ponto/<id>` | tudo preenchido                               |
| `relatorio-longo`                                   | os mesmos                   | textos da análise 50% mais longos             |
| `relatorio-duelos`                                  | os mesmos                   | o gráfico com as duas taxas                   |
| `relatorio-um-lugar`                                | `/relatorio`                | o relatório cheio, com um lugar do mapa só    |
| `relatorio-maior-conselho`                          | `/relatorio`                | o conselho que mais ocupa a primeira tela     |
| `sessao-1`, `sessao-8`, `sessao-8-maior-conselho`   | `/relatorio`                | a última sessão com uma e com oito partidas   |
| `sessao-casos`                                      | `/relatorio`                | empate, prorrogação longa e rendição          |
| `relatorio-vazio`                                   | `/relatorio`                | um ponto só, com listas vazias e campos nulos |
| `relatorio-so-de-olho`                              | `/relatorio`                | só um ponto, de certeza baixa                 |
| `nada`, `nada-vazio`                                | `/relatorio`                | nada a consertar                              |
| `nada-com-lugar`                                    | `/relatorio`                | nada a consertar, com um lugar para rever     |
| `nada-so-lugares`                                   | `/relatorio`                | dois lugares logo depois da abertura          |
| `atualizando`, `relatorio-api-fora`                 | `/relatorio`                | partidas novas chegando; a fonte fora         |
| `poucas`, `menos-de-20`                             | `/relatorio`                | ainda sem conselho; ainda sem números         |
| `carregando`, `carregando-inicio`, `carregando-100` | `/relatorio`                | busca parada em 64, 3 e 120 partidas          |
| `nao-encontrado`                                    | `/relatorio`                | nick que não existe                           |
| `api-fora`, `api-fora-sem-salvo`                    | `/relatorio`                | a fonte das partidas não responde             |
| `falha`                                             | `/relatorio`                | o próprio Retake não responde                 |

## Conferir

```bash
npm run lint
npm test
npm run build
npm run peso
npm run e2e
```

`npm run e2e` usa o Chrome instalado e o SDK do .NET 10, e precisa do `build` antes. Ele percorre o caminho completo no
que vai para o ar, com o servidor de verdade e uma HenrikDev de mentira, e abre cada estado de 360 a 1920 px, atrás de
rolagem lateral, texto cortado ou sobreposto, contraste baixo, foco invisível e erro no console. Também abre cada
painel, com mouse, toque e teclado, troca o filtro das últimas partidas, tira a arte da Riot e confere que o primeiro
conselho e o treino cabem na primeira tela, com a maior sessão. As portas são a 3283, a 3284 e a 13294; com `PORTA_E2E=3383`, por exemplo,
viram 3383, 3384 e 13394.

`npm run peso` falha se a primeira abertura do relatório passar de 200 KB comprimidos, sem contar as imagens, se uma imagem
passar de 16 KB ou se um exemplo for parar no pacote.

## Onde fica cada coisa

| Pasta                          | Papel                                                           |
| ------------------------------ | --------------------------------------------------------------- |
| `src/dados`                    | única porta dos dados; as telas só conhecem a interface `Fonte` |
| `src/dados/contrato.ts`        | o que o servidor responde; os testes dele leem este arquivo     |
| `src/dados/api.ts`             | os pedidos ao servidor                                          |
| `src/dados/exemplos`           | os exemplos e os estados do desenvolvimento                     |
| `src/filtro.ts`                | a escolha das últimas partidas, guardada na aba                 |
| `src/estilo/tema.css`          | cores, tamanhos e espaços; nenhuma cor aparece solta fora daqui |
| `src/estilo/base.css`          | as faixas da página, com o canto cortado, e o que toda tela usa |
| `src/arte`                     | os retratos e as armas da Riot, e mais nada                     |
| `src/componentes`, `src/telas` | as peças e as páginas, cada uma com o seu CSS                   |

Número chega cru e sai formatado por `src/formato.ts`. Frase vem pronta da análise: a tela não escreve conselho.

## Faixas

A página alterna faixas pretas e brancas. Cada bloco dentro do `main` é uma `.faixa`; com `.preta` ele troca as cores do
tema, e o que está dentro só usa as variáveis, sem saber em qual está. O canto cortado aparece sozinho onde a cor troca, e
faixas seguidas da mesma cor viram uma só. O rodapé é preto, então a página que termina em faixa preta ganha um espaço branco
antes dele. Os painéis são sempre brancos. Variável nova que dependa de uma cor precisa ser
refeita em cada faixa, como `--foco`. No alto contraste, todas viram as cores do aparelho.

## Letra

Barlow Semi Condensed (400 e 600), licença SIL OFL 1.1, em `public/licencas`. Os arquivos têm só os caracteres do
português; um nick com outros caracteres usa a fonte do sistema. Texto novo com símbolo que não está neles pede um recorte
novo, com [subset-font](https://github.com/papandreou/subset-font).

## Arte da Riot

`src/arte/agentes` e `src/arte/armas` vêm do Public Content Catalog, o pacote oficial da Riot, em WebP e no tamanho em que
aparecem. O nome do arquivo é o do jogo, em minúsculas e só com letras e números: `kayo.webp`. Um agente novo aparece como
silhueta com as duas primeiras letras até o retrato dele entrar na pasta.

O site funciona sem ela: apagar `src/arte` tira todas as imagens e o crédito delas, sem mudar código. Não entram logo, fonte,
foto de mapa nem ícone de habilidade.

---

O Retake não é endossado pela Riot Games.
