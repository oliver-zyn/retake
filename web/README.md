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
| `relatorio-vazio`                                   | `/relatorio`                | um ponto só, com listas vazias e campos nulos |
| `relatorio-so-de-olho`                              | `/relatorio`                | só um ponto, de certeza baixa                 |
| `nada`, `nada-vazio`                                | `/relatorio`                | nada a consertar                              |
| `nada-com-lugar`                                    | `/relatorio`                | nada a consertar, com um lugar para rever     |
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
explicação e cada treino com mouse, toque e teclado, troca o filtro das últimas partidas e confere que o primeiro
conselho cabe na primeira tela do celular. As portas são a 3283, a 3284 e a 13294; com `PORTA_E2E=3383`, por exemplo,
viram 3383, 3384 e 13394.

`npm run peso` falha se a primeira abertura do relatório passar de 200 KB comprimidos ou se um exemplo for parar no pacote.

## Onde fica cada coisa

| Pasta                          | Papel                                                           |
| ------------------------------ | --------------------------------------------------------------- |
| `src/dados`                    | única porta dos dados; as telas só conhecem a interface `Fonte` |
| `src/dados/contrato.ts`        | o que o servidor responde; os testes dele leem este arquivo     |
| `src/dados/api.ts`             | os pedidos ao servidor                                          |
| `src/dados/exemplos`           | os exemplos e os estados do desenvolvimento                     |
| `src/filtro.ts`                | a escolha das últimas partidas, guardada na aba                 |
| `src/estilo/tema.css`          | cores, tamanhos e espaços; nenhuma cor aparece solta fora daqui |
| `src/componentes`, `src/telas` | as peças e as páginas, cada uma com o seu CSS                   |

Número chega cru e sai formatado por `src/formato.ts`. Frase vem pronta da análise: a tela não escreve conselho.

## Fontes

Big Shoulders (800 a 900) e Barlow (400, 500 e 600), licença SIL OFL 1.1, em `public/licencas`. Os arquivos têm só os
caracteres do português; um nick com outros caracteres usa a fonte do sistema. Texto novo com símbolo que não está neles
pede um recorte novo, com [subset-font](https://github.com/papandreou/subset-font).

---

O Retake não é endossado pela Riot Games.
