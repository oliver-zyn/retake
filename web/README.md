# Retake na web

As telas do Retake: entrada, busca, relatório, prova de cada ponto e evolução da meta. React, Vite e TypeScript, sem
biblioteca de componentes nem de gráfico.

Por enquanto os dados são exemplos inventados. Nenhum deles vem de um jogador ou de uma partida.

## Rodar

Precisa do Node 24.

```bash
npm ci
npm run dev
```

Na entrada, qualquer `nick#tag` serve, e a busca de mentira leva uns 9 segundos. `Ninguem#0000` é o nick que não existe.
Assumir a meta do primeiro ponto já abre a evolução com 8 sessões.

## Abrir um estado pelo endereço

Só no `npm run dev`: junte `?estado=` ao endereço. O estado vale até recarregar a página sem ele.

| Estado                                              | Onde abrir                               | O que mostra                                  |
| --------------------------------------------------- | ---------------------------------------- | --------------------------------------------- |
| `relatorio`                                         | `/relatorio`, `/ponto/<id>`, `/evolucao` | tudo preenchido, sem meta assumida            |
| `relatorio-longo`                                   | os mesmos                                | textos da análise 50% mais longos             |
| `relatorio-vazio`                                   | `/relatorio`                             | um ponto só, com listas vazias e campos nulos |
| `relatorio-so-de-olho`                              | `/relatorio`                             | só um ponto, de certeza baixa                 |
| `nada`, `nada-vazio`                                | `/relatorio`                             | nada a consertar                              |
| `poucas`, `menos-de-20`                             | `/relatorio`                             | ainda sem conselho; ainda sem números         |
| `carregando`, `carregando-inicio`, `carregando-100` | `/relatorio`                             | busca parada em 64, 3 e 120 partidas          |
| `nao-encontrado`                                    | `/relatorio`                             | nick que não existe                           |
| `api-fora`, `api-fora-sem-salvo`                    | `/relatorio`                             | a fonte das partidas não responde             |
| `falha`                                             | `/relatorio`                             | o próprio Retake não responde                 |
| `meta`, `meta-nova`, `meta-bateu`, `meta-nao-bateu` | `/evolucao`                              | a meta em cada fase                           |

## Conferir

```bash
npm run lint
npm test
npm run build
npm run peso
npm run e2e
```

`npm run e2e` usa o Chrome instalado e precisa do `build` antes. Ele percorre o caminho completo no que vai para o ar e
abre cada estado de 360 a 1920 px, atrás de rolagem lateral, texto cortado ou sobreposto, contraste baixo, foco invisível
e erro no console. `npm run peso` falha se a primeira abertura do relatório passar de 200 KB comprimidos.

## Onde fica cada coisa

| Pasta                          | Papel                                                           |
| ------------------------------ | --------------------------------------------------------------- |
| `src/dados`                    | única porta dos dados; as telas só conhecem a interface `Fonte` |
| `src/dados/contrato.ts`        | formato do relatório, o mesmo que a análise escreve             |
| `src/dados/exemplos`           | os exemplos e os estados do desenvolvimento                     |
| `src/estilo/tema.css`          | cores, tamanhos e espaços; nenhuma cor aparece solta fora daqui |
| `src/componentes`, `src/telas` | as peças e as páginas, cada uma com o seu CSS                   |

Número chega cru e sai formatado por `src/formato.ts`. Frase vem pronta da análise: a tela não escreve conselho.

## Fontes

Big Shoulders (800 a 900) e Barlow (400, 500 e 600), licença SIL OFL 1.1, em `public/licencas`. Os arquivos têm só os
caracteres do português; um nick com outros caracteres usa a fonte do sistema. Texto novo com símbolo que não está neles
pede um recorte novo, com [subset-font](https://github.com/papandreou/subset-font).

---

O Retake não é endossado pela Riot Games.
