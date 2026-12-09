# FnBook

API .NET 10 em Clean Architecture (Domain / Application / Infrastructure / API) com SQLite, e o site
React + Vite em [`frontend/`](frontend/).

- Rotas da API, com exemplos de JSON e códigos HTTP: [API_ROUTES.md](API_ROUTES.md)
- Explicação linha a linha de cada fluxo (login, notícias, comentários...): [comentarios/](comentarios/README.md)

## Estrutura

```
src/
  FnBook.Domain/          entidades e interfaces de repositório
  FnBook.Application/     DTOs, serviços, mapeamentos, validação
  FnBook.Infrastructure/  EF Core, DbContext, migrations, repositórios, JWT
  FnBook.API/             controllers e composition root
tests/
  FnBook.AuthTests/       xUnit: API completa em memória (auth, rotas, jornadas do site)
  FnBook.IntegrationTests/ executável: migrations, serviços e controllers em SQLite em memória
frontend/                 site React + Vite
tools/seed-dataset/       dataset de exemplo para popular o banco
comentarios/              documentação dos fluxos
```

## Requisitos

| Ferramenta | Para quê |
| --- | --- |
| .NET SDK 10.0 | API e testes |
| Node.js 18+ e npm | site |
| `sqlite3` | aplicar o dataset de exemplo (opcional) |
| Docker | rodar a API em container (opcional) |

## Lançar o app (API + site)

Dois terminais, os dois a partir da raiz do repositório.

**Terminal 1: API em `http://localhost:5000`**

```bash
export Jwt__SigningKey="$(openssl rand -base64 48)"
export ConnectionStrings__DefaultConnection="Data Source=$PWD/fnbook.db"
export Admin__Emails__0="verificacao@fnbook.test"
dotnet run --project src/FnBook.API --urls http://localhost:5000
```

- Ao subir, a API aplica as migrations e promove a admin os e-mails de `Admin__Emails__*`.
- O banco fica em `fnbook.db` na raiz, ignorado pelo Git. Sem a segunda linha, a API usa
  `src/FnBook.API/fnbook.db`, que é versionado.
- O `dotnet run` usa o ambiente `Development`, que já libera o CORS para `http://localhost:5173`.
- A chave gerada com `openssl` muda a cada terminal: tokens antigos deixam de valer e é preciso
  entrar de novo. Para manter, use sempre o mesmo valor.

**Terminal 2: site em `http://localhost:5173`**

```bash
cd frontend
cp .env.example .env.local
npm install
npm run dev
```

Preencha `VITE_CARTO_BASEMAPS_KEY` no `.env.local` para o mapa usar o estilo da CARTO
(chave grátis em <https://www.carto.com/basemaps/apikey/>). Sem ela, o mapa usa o OpenStreetMap.
O `npm install` só é necessário na primeira vez e quando o `package.json` mudar.

**Primeira vez, com dados de exemplo:** suba a API uma vez, pare com `Ctrl+C`, rode o
[dataset](#dados-de-exemplo) e suba a API de novo.

## Dados de exemplo

[`tools/seed-dataset/`](tools/seed-dataset/README.md) traz 20 notícias checadas, 8 usuários
(1 admin), comentários, curtidas, notificações e interações.

```bash
sqlite3 -bail fnbook.db < tools/seed-dataset/seed_fnbook.sql
```

- Rode com a API parada e depois da primeira subida (que cria as tabelas).
- Pode rodar de novo sem duplicar dados.
- Contas `@fnbook.test`; o admin é `verificacao@fnbook.test`. A senha está no
  [README do dataset](tools/seed-dataset/README.md).
- No Docker o banco é `data/fnbook.db`.

## Scripts e comandos: quando usar

| Comando | Quando |
| --- | --- |
| `dotnet run --project src/FnBook.API --urls http://localhost:5000` | Desenvolver ou apresentar: sobe a API. |
| `cd frontend && npm run dev` | Desenvolver ou apresentar: sobe o site com recarga automática. |
| `cd frontend && npm run build` | Gerar o site estático em `frontend/dist/` para publicar. |
| `cd frontend && npm run preview` | Conferir o resultado do `build` antes de publicar. |
| `cd frontend && npm run lint` | Antes de commitar mudanças no site. |
| `sqlite3 -bail fnbook.db < tools/seed-dataset/seed_fnbook.sql` | Popular um banco novo com dados de exemplo. |
| `python3 -I tools/seed-dataset/gerar_seed.py` | Só depois de editar o dataset: regenera o `seed_fnbook.sql`. |
| `docker compose up --build -d` / `docker compose down` | Rodar / parar a API em container ([Docker](#rodar-a-api-via-docker)). |
| `entrypoint.sh` | Não rodar à mão: é o início do container, chamado pelo `Dockerfile`. |
| `dotnet tool restore` e `dotnet ef migrations add Nome ...` | Só ao mudar entidades ou o `AppDbContext` ([Banco de dados](#banco-de-dados)). |
| `dotnet test tests/FnBook.AuthTests` e `dotnet run --project tests/FnBook.IntegrationTests` | Antes de commitar mudanças na API ([Validação](#validação)). |

## Variáveis

Na API, cada chave do `appsettings` pode vir de variável de ambiente trocando `:` por `__`
(`Jwt:SigningKey` vira `Jwt__SigningKey`; listas usam `__0`, `__1`...).

**API**

| Variável | Padrão | Uso |
| --- | --- | --- |
| `Jwt__SigningKey` | — (obrigatória, ≥ 32 bytes) | Assina os tokens. A API não inicia sem ela. Nunca commitar. |
| `ConnectionStrings__DefaultConnection` | `Data Source=fnbook.db` | Arquivo SQLite (relativo a `src/FnBook.API`). |
| `Admin__Emails__0`, `__1`... | vazio | E-mails promovidos a `admin` ao iniciar a API. |
| `Cors__Origins__0`, `__1`... | `http://localhost:5173` em `Development` | Origens do site. Obrigatória fora de `Development`. |
| `ASPNETCORE_ENVIRONMENT` | `Development` no `dotnet run` | `Development` ativa o Swagger e o CORS local. |
| `Jwt__Issuer` / `Jwt__Audience` | `FnBook.API` / `FnBook.Client` | Emissor e audiência do token. |
| `Jwt__ExpirationMinutes` | `30` | Validade do token (1 a 1440). |
| `Login__MaxFailedAttempts` | `10` | Senhas erradas (mesmo e-mail e IP) antes do bloqueio. |
| `Login__LockoutMinutes` | `15` | Janela de contagem e duração do bloqueio (resposta `429`). |

**Site** (`frontend/.env.local`, modelo em [`frontend/.env.example`](frontend/.env.example))

| Variável | Padrão | Uso |
| --- | --- | --- |
| `VITE_API_BASE_URL` | `http://localhost:5000` | Endereço da API, sem `/api`. |
| `VITE_CARTO_BASEMAPS_KEY` | vazio | Chave dos mapas da CARTO. Vazia: mapa do OpenStreetMap. |

Variáveis `VITE_` vão para o navegador: não coloque segredos nelas. O `.env.local` é ignorado pelo Git.
Mudou o `.env.local`? Reinicie o `npm run dev`.

## Autenticação e perfis

Login por e-mail e senha emite um access token JWT (HS256). Regras completas de acesso por rota em
[API_ROUTES.md](API_ROUTES.md#acesso-e-permissões). Configurações em [Variáveis](#variáveis).

### Como criar um admin

Não existe rota pública para virar admin: o cadastro sempre cria `usuario`, e o `userType`
enviado no corpo é ignorado. O primeiro admin vem da configuração do servidor; os seguintes
podem ser promovidos por um admin.

**1. Cadastre a conta normalmente** (pelo site ou pela API):

```bash
curl -X POST http://localhost:5000/api/Users \
  -H "Content-Type: application/json" \
  -d '{"name":"Admin","email":"admin@exemplo.com","password":"uma-senha-forte"}'
```

**2. Informe o e-mail em `Admin:Emails`**, do jeito que for rodar a API. Maiúsculas e espaços
nas pontas não importam. Para mais de um admin, use `__1`, `__2`...

- Docker (o `docker-compose.yml` já repassa a variável):
  ```bash
  export Admin__Emails__0="admin@exemplo.com"
  ```
- Local (`dotnet run`): a mesma variável de ambiente, ou em `appsettings.Development.json`:
  ```json
  "Admin": { "Emails": [ "admin@exemplo.com" ] }
  ```

**3. Reinicie a API** (`docker compose up --build -d` ou `dotnet run` de novo). A promoção roda
na inicialização, logo depois das migrations, e o log mostra
`1 conta(s) promovida(s) a admin a partir de Admin:Emails`. Se a conta ainda não existia nesse
momento, nada acontece: cadastre e reinicie.

**4. Faça login de novo.** O perfil vai dentro do token, então um token emitido antes da
promoção continua `usuario` até expirar. Confira em `GET /api/Auth/me`: `"userType": "admin"`.

**5. Outros admins:** com o token de admin, chame
`PUT /api/Users/{id}/role` com `{"userType":"admin"}` (ou `"usuario"` para rebaixar). Tirar
um e-mail de `Admin:Emails` não rebaixa a conta; use essa rota.

## Rodar a API via Docker

Execute:
```bash
export Jwt__SigningKey="CHAVE"
```
Então:
```bash
docker compose up --build -d
```

API em `http://localhost:5000` (container escuta em 8080). Swagger em `http://localhost:5000/swagger`.

O banco SQLite fica em `./data/fnbook.db`, montado como volume em `/app/data`.
A API aplica as migrações do EF Core ao iniciar. Para criar novas migrações, execute:

```bash
dotnet tool restore
dotnet ef migrations add NomeDaMudanca --project src/FnBook.Infrastructure --startup-project src/FnBook.API --output-dir Data/Migrations
```

Se você já tinha um banco de testes criado com `EnsureCreated`, faça uma cópia se quiser guardar
os dados e remova os arquivos `fnbook.db`, `fnbook.db-wal` e `fnbook.db-shm` com a API parada.
Na próxima inicialização, as migrações criarão o banco novamente.

## Parar

```bash
docker compose down
```

## Funcionalidades implementadas

As entidades seguem os campos de `Modelagem dos dados.jpeg`, com DTOs, mapeamentos,
serviços, repositórios, configuração do EF Core e controllers.

| Recurso | Rota base | Operações |
| --- | --- | --- |
| Denuncia_Comentario | `/api/CommentReports` | GET, GET por ID, POST, PUT por ID, DELETE por ID; GET `/by-comment/{commentId}` |
| Notificacao | `/api/Notifications` | GET, GET por ID, POST, PUT por ID, DELETE por ID; GET `/by-user/{userId}`; PATCH `/{id}/read`; PATCH `/by-user/{userId}/read` |
| Fonte_Consultada | `/api/ConsultedSources` | GET, GET por ID, POST, PUT por ID, DELETE por ID; GET `/by-news/{newsId}` |
| Noticia_Similar | `/api/SimilarNews` | GET `/by-news/{newsId}`, GET/PUT/DELETE `/{newsId}/{similarNewsId}`, POST |

Os novos recursos validam a existência dos usuários, comentários e notícias referenciados.
Campos de data são definidos pelo servidor em UTC. Fontes aceitam URLs HTTP/HTTPS.
Notícias similares usam chave composta, similaridade de 0 a 1 e duas notícias distintas;
um par já cadastrado retorna HTTP 409. Os pares são direcionais, conforme a chave da modelagem.
Notificações de resposta e de curtida em comentário são criadas automaticamente e agrupadas
(uma por dono, comentário e tipo, com `quantidade`); também podem ser cadastradas pela API.

### Recursos usados pelo site

| Recurso | Regra |
| --- | --- |
| Visualizações e compartilhamentos (`POST /api/News/{id}/views` e `/shares`) | Exigem login e contam uma vez por usuário, para sempre. Cada uma grava uma linha em `Interacao_Noticia` e soma 1 no total da notícia. |
| Contagem de curtidas (`GET /api/like-counts`) | Pública; até 150 IDs por consulta, devolvidos na ordem pedida. |
| Título da notícia | Obrigatório, até 255 caracteres. |
| Data de nascimento | Opcional, de 01/01/1900 até hoje. |
| Autor do comentário | Cada comentário volta com `author` (`id`, `name`, `profilePicture`). |
| Erros | Toda resposta de erro tem o formato `{ "error": "mensagem" }`, inclusive validação. |

### Comentários

Comentários são publicados imediatamente ao serem cadastrados, sem aprovação prévia.
O CRUD está disponível em `/api/Comments`: GET e POST na rota base;
GET, PUT e DELETE em `/{id}`. A edição preserva a data de criação.
Para remover um comentário, use `DELETE /api/Comments/{id}`: retorna 204 ao excluir
ou 404 se o comentário não existir. Denúncias e notificações vinculadas são removidas
em cascata. Não há status ou campos de moderação nos DTOs e na entidade de comentário.

### Senhas

Novos cadastros usam o `PasswordHasher` do ASP.NET Identity (PBKDF2, salt aleatório,
210.000 iterações), com formato versionado, verificado no login. A senha e o hash
nunca são expostos nas respostas nem no token.

Senhas novas precisam ter de 8 a 128 caracteres e não podem ser só espaços. O login não
aplica essa política (só exige a senha), para que contas antigas continuem entrando.
Valores antigos em Base64 não são convertidos nem aceitos pelo verificador.

### Banco de dados

O histórico de migrations inclui:

- `RepairLegacySchema`: corrige a diferença entre os snapshots antigos e as migrations
  executáveis. Transfere `Users` para `Usuario`, preservando IDs, senhas e os demais
  dados existentes, atualiza a referência de `Origem` e cria `Categoria`,
  `Curtida_Comentario` e `Curtida_Noticia`.
- `AddPendingTables`: cria `Denuncia_Comentario`, `Notificacao`, `Fonte_Consultada` e
  `Noticia_Similar`, com índices, chaves estrangeiras e a restrição contra uma notícia
  ser similar a ela mesma. Remove os campos de moderação de `Comentario`.

A API aplica as migrations automaticamente ao iniciar com `MigrateAsync`.
Para aplicar manualmente ao banco configurado:

```bash
dotnet ef database update --project src/FnBook.Infrastructure --startup-project src/FnBook.API
```

As migrations anteriores foram preservadas. A atualização e o rollback são testados
em SQLite em memória, inclusive com usuários, origens e comentários existentes.
O rollback restaura o esquema anterior; dados de colunas ou tabelas removidas no
rollback não são recuperados ao reaplicar as migrations. O banco local do repositório
não é modificado pelos testes.

### Validação

```bash
dotnet build FnBook.sln
dotnet run --project tests/FnBook.IntegrationTests
dotnet test tests/FnBook.AuthTests
```

`tests/FnBook.AuthTests` (xUnit) sobe a API completa em memória e testa autenticação, JWT,
autorização, CORS e jornadas do frontend. Ver [tests/FnBook.AuthTests/README.md](tests/FnBook.AuthTests/README.md).

Os testes de integração são um executável sem dependências adicionais de framework
de testes.
Aplicam o histórico completo de migrations em SQLite em memória e verificam CRUD,
filtros, referências, publicação e exclusão de comentários, respostas dos controllers e hash de senha.
Falhas encerram o processo com erro, sem alterar o banco da aplicação.

## Pendências

- Refresh token e revogação de tokens (hoje o token vale até expirar).
