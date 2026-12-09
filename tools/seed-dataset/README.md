# Dataset seed — notícias falsas e boatos sem conclusão

`seed_fnbook.sql` popula o banco SQLite do FN Book com **20 notícias reais de circulação**, todas com fonte:

| Situação | Qtd | `verificado` | `verdadeiro_final` |
|---|---|---|---|
| Desmentidas por agências de checagem | 13 | 1 | 0 |
| Boatos virais sem conclusão oficial | 7 | 0 | NULL |

Inclui também: 27 UFs, 8 categorias, 8 usuários (1 admin), 20 fontes consultadas, 20 origens, 9 pares de notícias similares, 23 comentários (com respostas), curtidas, 2 denúncias, notificações agregadas e interações (visualização/compartilhamento).

Os textos das notícias são **paráfrases** do que circulou (nada copiado das reportagens); a `justificativa` resume a conclusão da checagem e `Fonte_Consultada.url` aponta para a checagem/reportagem original.

## Como aplicar

1. O banco precisa estar com a migration `20261209202052_AddBirthDateSharesAndNewsInteractions` aplicada (a API faz isso sozinha ao subir — `MigrateAsync` no `Program.cs`). Suba a API uma vez antes.
2. Com a API parada, rode no banco que ela usa (a partir da raiz do repositório):

```bash
sqlite3 -bail fnbook.db < tools/seed-dataset/seed_fnbook.sql
```

`fnbook.db` na raiz é o banco do `dotnet run` descrito no [README principal](../../README.md#lançar-o-app-api--site).
No Docker o banco é `data/fnbook.db`; essa pasta pertence ao root por causa do volume, então pode precisar de `sudo`.
Para guardar o estado anterior, copie o arquivo antes (ex.: `cp fnbook.db fnbook.antes-seed.db`).

O script é **idempotente** (IDs determinísticos + `INSERT OR IGNORE`) e roda em uma transação.

## Visualizações e compartilhamentos

`Noticia.visualizacoes` e `Noticia.compartilhamentos` não têm números inventados: o script grava `0` e, no fim,
copia para cada notícia do dataset a quantidade de linhas dela em `Interacao_Noticia` (uma por usuário e tipo),
como a API faz a cada visualização ou compartilhamento. Rodar o script num banco já populado realinha esses totais.

## Usuários de teste

Todos com a senha `FnBook@Seed2026`, e-mails `@fnbook.test`. O admin é `verificacao@fnbook.test` (é o `verificado_por` das notícias desmentidas). Os hashes estão no formato Identity V3 / 210 000 iterações, o mesmo do `PasswordHashService`.

## Regenerar

Edite `gerar_seed.py` e rode `python3 -I tools/seed-dataset/gerar_seed.py`.

## Fontes

Desmentidas: Aos Fatos (dengue, abacaxi, boldo, Alcione, cachorro na Venezuela, Artemis II, taxa de 27,5%, saidinha de Natal) e Boatos.org (chuva de rãs, pássaro Surakav, gafanhotos em Paris, ursos em Yellowstone, pterodáctilo em Ciudad Juárez).

Sem conclusão: Alagoas24Horas (sinal da Record News), Aventuras na História (animal em Pueblo), Metrópoles (objeto no Alasca), O Povo (vídeo dos seguranças, trending no Twitter), DOL (luzes em Parauapebas), Quenty (luzes na Barra da Tijuca, discussão no X), Pasquale Pillitteri (tweet sobre a Cloudflare).

G1 e Estadão bloqueiam acesso automatizado e não puderam ser lidos; nenhuma checagem deles entrou sem leitura.
