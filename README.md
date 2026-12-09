# FnBook — Backend

API .NET 10 em Clean Architecture (Domain / Application / Infrastructure / API).
O desenvolvimento local usa **SQLite** e a produção usa **Azure SQL Database**, alternados
pela configuração `Database:Provider`. As credenciais não ficam no repositório: use
**user-secrets** no desenvolvimento e **variáveis de ambiente** na implantação.

## Referência para o frontend

Consulte [todas as rotas da API](API_ROUTES.md), com exemplos de JSON, parâmetros,
códigos HTTP e observações para integração.

## Estrutura

```
src/
  FnBook.Domain/                          entidades e interfaces de repositório
  FnBook.Application/                     DTOs, serviços, mapeamentos
  FnBook.Infrastructure/                  EF Core, DbContext, repositórios e migrations SQLite
  FnBook.Infrastructure.SqlServerMigrations/  migrations específicas do Azure SQL Database
  FnBook.API/                             controllers e composition root
tools/
  FnBook.DataMigration/                   importa os dados do SQLite legado para o destino
tests/
  FnBook.IntegrationTests/                testes de integração em SQLite em memória
```

## Requisitos

- .NET SDK 10.0
- Docker Desktop (opcional, para rodar em container)
- Azure SQL Database (para produção)

## Configuração do banco

O provider é escolhido por `Database:Provider`:

| Valor | Uso |
| --- | --- |
| `Sqlite` | desenvolvimento local |
| `SqlServer` | Azure SQL Database / SQL Server |

O `appsettings.json` não contém connection string. O arquivo
`appsettings.Development.json` aponta para o SQLite local (`Data Source=fnbook.db`) e
`appsettings.Production.json` (versionado, sem credenciais) seleciona o provider
`SqlServer`. A connection string de produção deve vir de variável de ambiente ou
user-secrets — nunca de um arquivo versionado.

### Segredos no desenvolvimento (user-secrets)

Os user-secrets ficam fora do repositório, no perfil do usuário. Para rodar localmente
contra o Azure:

```bash
dotnet user-secrets set "Database:Provider" "SqlServer" --project src/FnBook.API
dotnet user-secrets set "ConnectionStrings:DefaultConnection" \
  "Server=tcp:SEU-SERVIDOR.database.windows.net,1433;Database=SEU-BANCO;User ID=SEU-USUARIO;Password=SUA-SENHA;Encrypt=True;TrustServerCertificate=False;Connection Timeout=30;" \
  --project src/FnBook.API
```

Para voltar ao SQLite local, remova os dois segredos:

```bash
dotnet user-secrets remove "Database:Provider" --project src/FnBook.API
dotnet user-secrets remove "ConnectionStrings:DefaultConnection" --project src/FnBook.API
```

Também é possível sobrescrever tudo em uma execução, sem gravar nada:

```bash
Database__Provider=SqlServer \
ConnectionStrings__DefaultConnection="Server=tcp:..." \
dotnet run --project src/FnBook.API
```

### Segredos na produção

Configure no Azure App Service, Container Apps ou no orquestrador:

```text
ASPNETCORE_ENVIRONMENT=Production
Database__Provider=SqlServer
ConnectionStrings__DefaultConnection=Server=tcp:...
```

Marque `ConnectionStrings__DefaultConnection` como secret/app setting protegido. Nunca
coloque a connection string em `appsettings*.json`, no `Dockerfile` ou no
`docker-compose.yml`.

### Azure SQL Database

1. Crie um servidor e um banco no Azure SQL Database.
2. Libere no firewall apenas os IPs necessários (ou use a integração de rede da sua
   plataforma de hospedagem).
3. Use `Encrypt=True;TrustServerCertificate=False` na connection string.
4. A API aplica as migrations automaticamente ao iniciar. A identidade usada pela
   aplicação precisa de permissão para criar/alterar objetos (por exemplo, `db_ddladmin`)
   ou as migrations devem ser aplicadas manualmente antes do deploy.
5. Para produção, prefira autenticação com Microsoft Entra ID (passwordless) em vez de
   usuário/senha. O provider já aceita uma connection string com
   `Authentication=Active Directory Default`.

## Rodar local (host)

Configure uma chave de assinatura JWT (mínimo de 32 bytes UTF-8). A aplicação não embarca segredo: use variável de ambiente ou user-secrets.

```bash
export Jwt__SigningKey="$(openssl rand -base64 48)"
```

O CORS para desenvolvimento já está configurado em `src/FnBook.API/appsettings.Development.json` (`http://localhost:5173`). Se precisar de outra origem, defina `Cors__Origins__0` (ou ajuste a configuração).

Então:

```bash
dotnet restore FnBook.sln
dotnet build FnBook.sln
dotnet tool restore
dotnet run --project src/FnBook.API
```

## Rodar com Docker Compose

Copie `.env.example` para `.env` e defina pelo menos `Jwt__SigningKey` (obrigatória no `docker-compose.yml`):

```bash
cp .env.example .env
# edite .env e defina Jwt__SigningKey
docker compose up --build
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

O SQLite local fica em `src/FnBook.API/fnbook.db`. A API aplica as migrations SQLite ao
iniciar. O arquivo do banco é ignorado pelo Git.

### Alternar entre local e produção

```bash
# Desenvolvimento (padrão): appsettings.Development.json + SQLite local
dotnet run --project src/FnBook.API/FnBook.API.csproj

# Produção: appsettings.Production.json + Azure SQL Database
ConnectionStrings__DefaultConnection="Server=tcp:..." \
dotnet run --project src/FnBook.API/FnBook.API.csproj -prod
```

O parâmetro `-prod` (ou `--prod`) define `ASPNETCORE_ENVIRONMENT=Production` antes de
criar o host, sobrescrevendo o `Development` fixado no `launchSettings.json`. A API então
usa o provider `SqlServer` e aplica as migrations do Azure ao iniciar.

A connection string continua vindo de variável de ambiente, porque em `Production` os
user-secrets não são carregados. Se preferir não digitá-la a cada execução, exporte-a na
sessão ou use um arquivo `.env` local (ignorado pelo Git) e carregue com
`set -a; source .env; set +a`.

## Rodar via Docker

Execute:
```bash
export Jwt__SigningKey="CHAVE"
```
Então:
```bash
cp .env.example .env
# edite o .env conforme o ambiente
docker compose up --build -d
```

API em `http://localhost:5000` (container escuta em 8080). Swagger em
`http://localhost:5000/swagger`.

Por padrão o `docker-compose.yml` usa SQLite em `./data/fnbook.db`, montado como volume
em `/app/data`. Para usar o Azure, preencha `DATABASE_PROVIDER=SqlServer` e
`DB_CONNECTION_STRING` no `.env`. O `.env` é ignorado pelo Git.

## Migrations

Como o EF Core gera migrations específicas por provider, existem dois conjuntos:

- **SQLite (desenvolvimento):** `src/FnBook.Infrastructure/Data/Migrations`
- **SQL Server (Azure):** `src/FnBook.Infrastructure.SqlServerMigrations/Migrations`

Sempre que o modelo mudar, gere uma migration para cada provider:

```bash
# SQLite
dotnet ef migrations add NomeDaMudanca \
  --project src/FnBook.Infrastructure \
  --startup-project src/FnBook.API \
  --output-dir Data/Migrations

# SQL Server
dotnet ef migrations add NomeDaMudanca \
  --project src/FnBook.Infrastructure.SqlServerMigrations \
  --startup-project src/FnBook.Infrastructure.SqlServerMigrations \
  --output-dir Migrations
```

Aplicar manualmente no SQLite:

```bash
dotnet ef database update \
  --project src/FnBook.Infrastructure \
  --startup-project src/FnBook.API
```

Aplicar manualmente no Azure:

```bash
ConnectionStrings__DefaultConnection="Server=tcp:..." \
dotnet ef database update \
  --project src/FnBook.Infrastructure.SqlServerMigrations \
  --startup-project src/FnBook.Infrastructure.SqlServerMigrations
```

O projeto de migrations do SQL Server contém um `DesignTimeDbContextFactory` que lê
`ConnectionStrings__DefaultConnection` do ambiente. Sem essa variável ele usa apenas um
placeholder local para gerar migrations; nenhuma credencial é gravada nos arquivos.

## Migrar os dados do SQLite para o Azure

A ferramenta `tools/FnBook.DataMigration` lê o SQLite legado e grava no destino. Ela:

- converte os IDs inteiros antigos em **GUIDs determinísticos**;
- remapeia todas as chaves estrangeiras;
- valida referências e compara a contagem de registros ao final;
- ignora as colunas antigas de moderação (`status`, `moderado_por`, `data_moderacao`);
- define `ativo = true` para usuários, pois a tabela legada não possui essa coluna;
- importa comentários com `status = 'oculto'` como comentários normais, pois o modelo
  atual não possui moderação.

Passos:

1. Guarde o arquivo SQLite legado fora do repositório (por exemplo,
   `~/fnbook-backups/fnbookasdasd.db`). Ele contém dados pessoais e nunca deve ser
   commitado.
2. Garanta que o schema do destino está atualizado (a API aplica as migrations ao
   iniciar, ou use o comando de `database update` acima).
3. Valide a leitura sem alterar o destino:

```bash
dotnet run --project tools/FnBook.DataMigration -- \
  --source ~/fnbook-backups/fnbookasdasd.db \
  --dry-run
```

4. Importe para o Azure (o provider padrão da ferramenta é `SqlServer`):

```bash
export ConnectionStrings__DefaultConnection="Server=tcp:..."
dotnet run --project tools/FnBook.DataMigration -- \
  --source ~/fnbook-backups/fnbookasdasd.db
```

Se o destino já tiver dados, a ferramenta aborta. Para limpar as tabelas do destino e
importar novamente, use `--overwrite` (operação destrutiva, executada em transação).

Para testar a importação localmente, usando um SQLite novo como destino:

```bash
dotnet run --project tools/FnBook.DataMigration -- \
  --source ~/fnbook-backups/fnbookasdasd.db \
  --target-provider Sqlite \
  --target-connection "Data Source=/tmp/fnbook-migrated.db"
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

As migrations SQLite preservam o histórico do desenvolvimento local:

- `RepairLegacySchema`: corrige a diferença entre os snapshots antigos e as migrations
  executáveis. Transfere `Users` para `Usuario`, preservando IDs, senhas e os demais
  dados existentes, atualiza a referência de `Origem` e cria `Categoria`,
  `Curtida_Comentario` e `Curtida_Noticia`.
- `AddPendingTables`: cria `Denuncia_Comentario`, `Notificacao`, `Fonte_Consultada` e
  `Noticia_Similar`, com índices, chaves estrangeiras e a restrição contra uma notícia
  ser similar a ela mesma. Remove os campos de moderação de `Comentario`.

O SQL Server possui uma migration inicial própria, criada a partir do modelo atual
(`InitialCreate`), porque migrations do EF Core não são portáveis entre providers.
O rollback SQLite continua coberto pelos testes; o rollback SQL Server deve ser validado
no ambiente do Azure antes de uso em produção.

## Validação

```bash
dotnet build FnBook.sln
dotnet run --project tests/FnBook.IntegrationTests
dotnet test tests/FnBook.AuthTests
```

`tests/FnBook.AuthTests` (xUnit) sobe a API completa em memória e testa autenticação, JWT,
autorização, CORS e jornadas do frontend. Ver [tests/FnBook.AuthTests/README.md](tests/FnBook.AuthTests/README.md).

Os testes de integração são um executável sem dependências adicionais de framework
de testes.
Aplicam o histórico completo de migrations SQLite em memória e verificam CRUD,
filtros, referências, publicação e exclusão de comentários, respostas dos controllers e hash de senha.
Falhas encerram o processo com erro, sem alterar o banco da aplicação.
Os testes não acessam o Azure e não substituem uma validação das migrations SQL Server
no banco real.

## Segurança

- `.env`, arquivos `*.db`, `*.mdf`, `*.ldf` e backups estão no `.gitignore`.
- `appsettings.Production.json` é versionado apenas com o provider `SqlServer`; a
  connection string vem de variável de ambiente ou user-secrets.
- O antigo `src/FnBook.API/fnbook.db` foi removido do rastreamento do Git. O conteúdo
  histórico verificado tinha 1 notícia e 0 usuários, mas confira o histórico antes de
  publicar o repositório.
- O arquivo legado `fnbookasdasd.db` contém e-mails e hashes de senha e fica fora do
  repositório (`~/fnbook-backups/` por padrão). Nunca o versione.
- O `.dockerignore` exclui bancos locais, `.env` e `appsettings.Production.json` para
  não embutir segredos na imagem.
- Restrinja o firewall do Azure SQL e use o menor privilégio possível.
- Mantenha `Encrypt=True` e `TrustServerCertificate=False` em produção.
- Prefira Microsoft Entra ID (Managed Identity) no lugar de usuário/senha.

## Pendências

- Refresh token e revogação de tokens (hoje o token vale até expirar).
