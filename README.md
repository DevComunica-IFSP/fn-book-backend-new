# FnBook — Backend

API .NET 10 em Clean Architecture (Domain / Application / Infrastructure / API), persistência SQLite.

## Referência para o frontend

Consulte [todas as rotas da API](API_ROUTES.md), com exemplos de JSON, parâmetros,
códigos HTTP e observações para integração.

## Estrutura

```
src/
  FnBook.Domain/          entidades e interfaces de repositório
  FnBook.Application/     DTOs, serviços, mapeamentos
  FnBook.Infrastructure/  EF Core, DbContext, repositórios
  FnBook.API/             controllers e composition root
```

## Requisitos

- .NET SDK 10.0
- Docker Desktop (opcional, para rodar em container)

## Rodar local (host)

configure uma chave para assinatura de JWT. Atualmente a aplicação não suporta de forma explícita um banco de secrets.
Use uma chave única a fim de não tornar tokens anteriores inválidos.

Execute:
```bash
export Jwt__SigningKey="$(openssl rand -base64 48)"
```
Então:
```bash
dotnet restore FnBook.sln
dotnet build FnBook.sln
dotnet tool restore
dotnet run --project src/FnBook.API
```
## Autenticação e perfis

Login por e-mail e senha emite um access token JWT (HS256). Regras completas de acesso por rota em
[API_ROUTES.md](API_ROUTES.md#acesso-e-permissões). Configurações:

| Chave | Padrão | Uso |
| --- | --- | --- |
| `Jwt:SigningKey` | — (obrigatória, ≥ 32 bytes) | Assinatura dos tokens. A API não inicia sem ela. |
| `Jwt:Issuer` / `Jwt:Audience` | `FnBook.API` / `FnBook.Client` | Emissor e audiência do token. |
| `Jwt:ExpirationMinutes` | `30` | Validade do token (1 a 1440). |
| `Cors:Origins` | — (obrigatória) | Origens do frontend. |
| `Admin:Emails` | vazio | E-mails promovidos a `admin` ao iniciar a API. |
| `Login:MaxFailedAttempts` | `10` | Senhas erradas (mesmo e-mail e IP) antes do bloqueio. |
| `Login:LockoutMinutes` | `15` | Janela de contagem e duração do bloqueio (resposta `429`). |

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

## Rodar via Docker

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
| Notificacao | `/api/Notifications` | GET, GET por ID, POST, PUT por ID, DELETE por ID; GET `/by-user/{userId}`; PATCH `/{id}/read` |
| Fonte_Consultada | `/api/ConsultedSources` | GET, GET por ID, POST, PUT por ID, DELETE por ID; GET `/by-news/{newsId}` |
| Noticia_Similar | `/api/SimilarNews` | GET `/by-news/{newsId}`, GET/PUT/DELETE `/{newsId}/{similarNewsId}`, POST |

Os novos recursos validam a existência dos usuários, comentários e notícias referenciados.
Campos de data são definidos pelo servidor em UTC. Fontes aceitam URLs HTTP/HTTPS.
Notícias similares usam chave composta, similaridade de 0 a 1 e duas notícias distintas;
um par já cadastrado retorna HTTP 409. Os pares são direcionais, conforme a chave da modelagem.
Notificações são cadastradas e atualizadas explicitamente pela API.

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
