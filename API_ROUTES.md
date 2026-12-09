# Rotas da API FnBook — referência para o frontend

Atualizado em **06/12/2026**, a partir dos controllers, DTOs e serviços deste repositório.
O catálogo contém **65 operações HTTP** em 13 controllers.

## Connection

| Ambiente | URL base |
| --- | --- |
| Local, perfil `FnBook.API` de `launchSettings.json` | `https://localhost:62230` |
| Local, HTTP do mesmo perfil | `http://localhost:62231` (a aplicação usa redirecionamento para HTTPS) |
| Docker Compose | `http://localhost:5000` |

Use uma variável de ambiente do frontend para a URL base. Ela não inclui `/api`;
as rotas abaixo já incluem esse prefixo. Portas podem mudar quando sobrescritas na execução.
Em desenvolvimento, o Swagger está em `/swagger` e o documento OpenAPI em `/swagger/v1/swagger.json`.

A chave de assinatura do token (`Jwt:SigningKey`) deve ser fornecida pela configuração da aplicação.
Os endereços do CORS podem ser alterados em `docker-compose.yml`.

## Acesso e permissões

Envie o token no cabeçalho `Authorization: Bearer <accessToken>`. Todas as tabelas de rotas têm
uma coluna **Acesso**:

| Acesso | Quem pode |
| --- | --- |
| Público | Qualquer pessoa, sem token. |
| Logado | Qualquer usuário com token válido. Sem token (ou com token expirado/inválido) → `401`. |
| Dono ou admin | O dono do recurso ou um admin. Outro usuário logado → `403`. |
| Admin | Somente o perfil `admin`. Usuário comum → `403`. |

Regras que valem para toda a API:

- **A identidade vem do token, nunca do corpo.** Autor de notícia (`createdBy`), autor de comentário,
  quem curte e quem denuncia são sempre o usuário do token (claim `sub`). Campos como `userId` ou
  `createdBy` enviados no corpo são ignorados.
- **Perfis:** `usuario` (todo cadastro público) e `admin`. O perfil só muda por
  `PUT /api/Users/{id}/role` (admin) ou pela configuração `Admin:Emails` (ver README).
  Como o perfil fica dentro do token, a troca vale a partir do próximo login.
- **E-mail:** uma única regra no cadastro, na edição do perfil e no login: obrigatório, formato válido,
  até 255 caracteres. É gravado e comparado na forma canônica (sem espaços nas pontas, minúsculo):
  `Ana@X.com` e `ana@x.com` são a mesma conta.
- **Senha:** de 8 a 128 caracteres, sem ser só espaços. O login apenas exige a senha.
- **`401` x `403` x `404`:** `401` = sem sessão válida (o frontend deve pedir login); `403` = logado,
  mas sem permissão; `404` = recurso ou rota inexistente.

## Convenções

- Requisições com corpo usam `Content-Type: application/json`; respostas JSON usam nomes em `camelCase`.
- Substitua `{id}`, `{newsId}`, `{userId}`, `{ufId}`, `{commentId}` e `{similarNewsId}` por GUIDs reais, sem chaves. GUID malformado no caminho não atende à rota e retorna `404`.
- Os GUIDs dos exemplos são ilustrativos. Campos que referenciam outros recursos devem usar os IDs retornados pelos respectivos cadastros.
- Datas são strings ISO 8601. Para enviar uma data, prefira UTC com `Z`, por exemplo `2026-10-21T15:00:00Z`.
- `GET` de coleção retorna um array direto, sem envelope, paginação, busca ou ordenação configurável. Sem resultados, retorna `200` com `[]`, inclusive nas rotas de filtro.
- `GET` por identificador retorna um objeto. `POST` bem-sucedido retorna `201`, o objeto criado e o header `Location`.
- `PUT` recebe o conjunto completo de campos editáveis. Campos omitidos podem ser substituídos por valores padrão; não trate `PUT` como atualização parcial.
- `DELETE` bem-sucedido retorna `204` sem corpo. Não execute `response.json()` nessa resposta.
- `string`, número, booleano e `null` nos exemplos representam os tipos JSON enviados. IDs são strings de GUID; datas também são strings.

## Disponibilidade atual

Categorias, curtidas de notícias e curtidas de comentários têm seus serviços e
repositórios registrados na injeção de dependências, assim como os demais recursos.

As tabelas precisam estar atualizadas pelas migrations. A API executa `MigrateAsync`
on startup; database instructions are in the [README](README.md#database-initialization).

## Índice

- [Acesso e permissões](#acesso-e-permissões)
- [Autenticação](#autenticação)
- [Usuários](#usuarios)
- [UFs](#ufs)
- [Categorias](#categorias)
- [Notícias](#noticias)
- [Origens](#origens)
- [Comentários](#comentarios)
- [Denúncias de comentários](#denuncias)
- [Notificações](#notificacoes)
- [Fontes consultadas](#fontes)
- [Notícias similares](#similares)
- [Curtidas de notícias](#curtidas-noticias)
- [Curtidas de comentários](#curtidas-comentarios)
- [Contagem de curtidas](#contagem-curtidas)
- [Erros e códigos HTTP](#erros-e-codigos-http)
- [Exemplo de consumo com fetch](#exemplo-de-consumo-com-fetch)

<a id="autenticação"></a>

## Autenticação

| Método | Rota | Ação | Acesso | Respostas |
| --- | --- | --- | --- | --- |
| `POST` | `/api/Auth/login` | Validar credenciais e emitir um token JWT | Público | `200`, `400`, `401`, `429` |
| `GET` | `/api/Auth/me` | Identidade contida no access token | Logado | `200`, `401` |

`POST /api/Auth/login` recebe `email` e `password`. E-mail inexistente, senha errada e conta inativa
produzem a mesma resposta `401` (`{"error": "Email ou senha inválidos"}`), com o mesmo custo de
processamento, para não revelar quais e-mails têm cadastro. E-mail fora da regra ou senha ausente → `400`.

**Limite de tentativas:** depois de 10 senhas erradas para o mesmo e-mail e IP em 15 minutos, o login
responde `429` com o cabeçalho `Retry-After` (segundos) até o fim da janela, mesmo com a senha certa.
Um login certo zera a contagem. Valores configuráveis em `Login:MaxFailedAttempts` e `Login:LockoutMinutes`.

Uma resposta bem-sucedida contém accessToken, tokenType, issuedAtUtc, expiresAtUtc e uma representação segura dos dados do usuário. A senha e o hash da senha nunca são incluídos. O tempo de validade padrão do token de acesso é de 30 minutos.

GET /api/Auth/me exige um token Bearer válido e retorna as claims de identidade incorporadas nesse token. Não consulta novamente o usuário no SQLite. Portanto, o token representa o estado do usuário no momento em que foi emitido até que expire.

### Login request

```json
{
  "email": "maria@example.com",
  "password": "your-password"
}
```

### Login response

```json
{
  "accessToken": "<signed-jwt>",
  "tokenType": "Bearer",
  "issuedAtUtc": "2026-11-25T12:00:00Z",
  "expiresAtUtc": "2026-11-25T12:30:00Z",
  "user": {
    "id": "00000001-0000-0000-0000-000000000001",
    "name": "Maria Silva",
    "email": "maria@example.com",
    "profilePicture": null,
    "stateId": null,
    "userType": "usuario",
    "contributorScore": 0,
    "isActive": true,
    "createdAt": "2026-11-25T11:00:00Z",
    "updatedAt": null
  }
}
```

### Authenticated identity response

```json
{
  "id": "00000001-0000-0000-0000-000000000001",
  "name": "Maria Silva",
  "email": "maria@example.com",
  "userType": "usuario"
}
```

### Requisição autenticada

```bash
curl http://localhost:5000/api/Auth/me \
  -H "Authorization: Bearer <accessToken>"
```

<a id="usuarios"></a>

## Usuários

| Método | Rota | Ação | Acesso | Respostas |
| --- | --- | --- | --- | --- |
| `GET` | `/api/Users` | Listar | Logado | `200` |
| `GET` | `/api/Users/{id}` | Consultar por ID | Logado | `200`, `404` |
| `POST` | `/api/Users` | Cadastrar | Público | `201`, `400` |
| `PUT` | `/api/Users/{id}` | Atualizar perfil | Dono ou admin | `200`, `400`, `403`, `404` |
| `PUT` | `/api/Users/{id}/role` | Trocar perfil (`userType`) | Admin | `200`, `400`, `403`, `404` |
| `DELETE` | `/api/Users/{id}` | Excluir | Dono ou admin | `204`, `403`, `404` |

**Dados devolvidos:** admin recebe o objeto completo em todas as consultas; o próprio usuário recebe o
objeto completo do seu `id`; para os demais, `GET` devolve o **perfil público, sem `email`, `isActive`,
`createdAt` e `updatedAt`**.

`POST` valida nome (obrigatório, até 200 caracteres), e-mail e senha conforme as regras de
[Acesso e permissões](#acesso-e-permissões). E-mail já cadastrado (em qualquer caixa) retorna `400`,
inclusive no `PUT`. O perfil é sempre `usuario`: um `userType` enviado no cadastro ou no `PUT` é ignorado.
A senha é enviada somente no cadastro; senha e hash nunca são retornados. `stateId` e `profilePicture`
aceitam `null`. `birthDate` é opcional, no formato `"AAAA-MM-DD"`, entre `1900-01-01` e hoje; fora disso → `400`.
Só aparece no objeto completo, nunca no perfil público. `profilePicture` é o **link** (URL) da imagem, com até 500 caracteres; a imagem
em si (base64) não é aceita e retorna `400`, no `POST` e no `PUT`. `createdAt` e `updatedAt` são definidos pelo servidor. `DELETE` exclui o registro;
não é uma operação de desativação.

### Corpo do POST

```json
{
  "name": "Maria Silva",
  "email": "maria@example.com",
  "password": "senha-de-exemplo",
  "profilePicture": null,
  "birthDate": "2001-05-20",
  "stateId": "00000004-0000-0000-0000-000000000001"
}
```

### Corpo do PUT

```json
{
  "name": "Maria Silva",
  "email": "maria@example.com",
  "profilePicture": null,
  "birthDate": "2001-05-20",
  "stateId": "00000004-0000-0000-0000-000000000001"
}
```

### Corpo do PUT /role (admin)

Valores aceitos: `usuario` e `admin`. Outro valor → `400`.

```json
{
  "userType": "admin"
}
```

### Objeto de resposta completo

Cadastro, atualização, consultas do próprio usuário e todas as consultas de admin.

```json
{
  "id": "00000001-0000-0000-0000-000000000001",
  "name": "Maria Silva",
  "email": "maria@example.com",
  "profilePicture": null,
  "birthDate": "2001-05-20",
  "stateId": "00000004-0000-0000-0000-000000000001",
  "userType": "usuario",
  "contributorScore": 0,
  "isActive": true,
  "createdAt": "2026-10-21T15:00:00Z",
  "updatedAt": null
}
```

### Perfil público

Consultas de usuário comum sobre outras contas.

```json
{
  "id": "00000001-0000-0000-0000-000000000001",
  "name": "Maria Silva",
  "profilePicture": null,
  "stateId": "00000004-0000-0000-0000-000000000001",
  "userType": "usuario",
  "contributorScore": 0
}
```

<a id="ufs"></a>

## UFs

| Método | Rota | Ação | Acesso | Respostas |
| --- | --- | --- | --- | --- |
| `GET` | `/api/Ufs` | Listar | Público | `200` |
| `GET` | `/api/Ufs/{id}` | Consultar por ID | Público | `200`, `404` |
| `POST` | `/api/Ufs` | Cadastrar | Admin | `201`, `400`, `409` |
| `PUT` | `/api/Ufs/{id}` | Atualizar | Admin | `200`, `400`, `404`, `409` |
| `DELETE` | `/api/Ufs/{id}` | Excluir | Admin | `204`, `404`, `409` |

`sigla` deve conter duas letras de A a Z; é aparada e convertida para maiúsculas. `nome` deve ter conteúdo e até 100 caracteres após remover espaços das extremidades. Sigla duplicada retorna `409`. A exclusão de uma UF vinculada a uma origem também retorna `409`. O identificador da resposta se chama **`ufId`**, embora o parâmetro da rota seja `{id}`.

### Corpo do POST e do PUT

```json
{
  "sigla": "SP",
  "nome": "São Paulo"
}
```

### Objeto de resposta

O mesmo formato é usado nos itens das listagens e nas respostas de cadastro, atualização e consulta.

```json
{
  "ufId": "00000004-0000-0000-0000-000000000001",
  "sigla": "SP",
  "nome": "São Paulo"
}
```

<a id="categorias"></a>

## Categorias

| Método | Rota | Ação | Acesso | Respostas |
| --- | --- | --- | --- | --- |
| `GET` | `/api/Categories` | Listar | Público | `200` |
| `GET` | `/api/Categories/{id}` | Consultar por ID | Público | `200`, `404` |
| `POST` | `/api/Categories` | Cadastrar | Admin | `201` |
| `PUT` | `/api/Categories/{id}` | Atualizar | Admin | `200`, `404` |
| `DELETE` | `/api/Categories/{id}` | Excluir | Admin | `204`, `404` |

O corpo de cadastro e atualização contém apenas `name`.

### Corpo do POST e do PUT

```json
{
  "name": "Política"
}
```

### Objeto de resposta

O mesmo formato é usado nos itens das listagens e nas respostas de cadastro, atualização e consulta.

```json
{
  "id": "00000005-0000-0000-0000-000000000001",
  "name": "Política"
}
```

<a id="noticias"></a>

## Notícias

| Método | Rota | Ação | Acesso | Respostas |
| --- | --- | --- | --- | --- |
| `GET` | `/api/News` | Listar | Público | `200` |
| `GET` | `/api/News/{id}` | Consultar por ID | Público | `200`, `404` |
| `POST` | `/api/News` | Cadastrar | Logado | `201`, `400` |
| `PUT` | `/api/News/{id}` | Atualizar | Dono ou admin | `200`, `400`, `404` |
| `PUT` | `/api/News/{id}/verification` | Verificar (veredito final) | Admin | `200`, `400`, `404` |
| `DELETE` | `/api/News/{id}` | Excluir | Dono ou admin | `204`, `404` |
| `POST` | `/api/News/{id}/views` | Registrar uma visualização | Logado | `200`, `404` |
| `POST` | `/api/News/{id}/shares` | Registrar um compartilhamento | Logado | `200`, `404` |

**Título e texto:** `title` é obrigatório, com até 255 caracteres; `text` é obrigatório. Fora disso → `400`.

**Contadores:** `views` e `shares` começam em zero e não são recebidos no corpo. `POST` em `/views` ou `/shares`
exige token e conta **uma única vez por usuário em cada notícia**, para sempre: quem já viu (ou compartilhou) e envia de
novo não soma. A resposta é sempre o total atual como número (por exemplo `7`). Não há corpo na requisição. Visitante
sem login recebe `401`: o frontend só deve chamar essas rotas quando houver sessão.

`createdBy` é o usuário do token, definido no `POST` e nunca alterado; `views` começa em zero e não é recebido no corpo. Notícias antigas sem autor só podem ser editadas ou apagadas por admin. O `GET` não incrementa visualizações: o frontend logado chama `POST /views` ao abrir a notícia. `aiTruth` e `finalTruth` são booleanos anuláveis: `null` representa ausência de classificação. `aiConfidence` é um número decimal anulável; `aiClassificationDate` e `verificationDate` são datas anuláveis. `image`, `categoryId`, `contentHash`, `justification`, `aiModel`, `verifiedBy` e `embedding` também aceitam `null`. `embedding` é uma string, não um array numérico. Não há endpoint específico para classificar com IA: os campos `ai*` são recebidos pelo CRUD atual.

**Verificação:** `finalTruth`, `isVerified`, `verifiedBy` e `verificationDate` não são aceitos no `POST` nem no `PUT` (se enviados, são ignorados). Só um admin verifica, por `PUT /api/News/{id}/verification` com `{ "finalTruth": true }` ou `false`; o servidor preenche `isVerified: true`, `verifiedBy` (o admin do token) e `verificationDate`. Repetir a chamada troca o veredito. Se o título ou o texto mudarem depois, a verificação é desfeita (os quatro campos voltam a `null`/`false`), porque o veredito vale para o conteúdo que o admin conferiu.

### Corpo do POST

```json
{
  "title": "Título da notícia",
  "text": "Texto completo da notícia",
  "image": null,
  "categoryId": "00000005-0000-0000-0000-000000000001",
  "contentHash": null,
  "aiTruth": null,
  "justification": null,
  "aiModel": null,
  "aiConfidence": null,
  "aiClassificationDate": null,
  "embedding": null
}
```

### Corpo do PUT

```json
{
  "title": "Título da notícia",
  "text": "Texto completo da notícia",
  "image": null,
  "categoryId": "00000005-0000-0000-0000-000000000001",
  "contentHash": null,
  "aiTruth": null,
  "justification": null,
  "aiModel": null,
  "aiConfidence": null,
  "aiClassificationDate": null,
  "embedding": null
}
```

### Corpo do PUT /verification (admin)

```json
{
  "finalTruth": false
}
```

### Objeto de resposta

O mesmo formato é usado nos itens das listagens e nas respostas de cadastro, atualização e consulta.

```json
{
  "id": "00000002-0000-0000-0000-000000000001",
  "title": "Título da notícia",
  "text": "Texto completo da notícia",
  "image": null,
  "categoryId": "00000005-0000-0000-0000-000000000001",
  "contentHash": null,
  "createdBy": "00000001-0000-0000-0000-000000000001",
  "views": 0,
  "shares": 0,
  "aiTruth": null,
  "justification": null,
  "aiModel": null,
  "aiConfidence": null,
  "aiClassificationDate": null,
  "finalTruth": null,
  "isVerified": false,
  "verifiedBy": null,
  "verificationDate": null,
  "embedding": null
}
```

<a id="origens"></a>

## Origens

| Método | Rota | Ação | Acesso | Respostas |
| --- | --- | --- | --- | --- |
| `GET` | `/api/NewsOrigins` | Listar | Logado | `200` |
| `GET` | `/api/NewsOrigins/{id}` | Consultar por ID | Logado | `200`, `404` |
| `GET` | `/api/NewsOrigins/by-news/{newsId}` | Listar por notícia | Logado | `200` |
| `POST` | `/api/NewsOrigins` | Cadastrar | Admin | `201`, `400` |
| `PUT` | `/api/NewsOrigins/{id}` | Atualizar | Admin | `200`, `400`, `404` |
| `DELETE` | `/api/NewsOrigins/{id}` | Excluir | Admin | `204`, `404` |

`userId`, `newsId`, `ufId` e `date` são obrigatórios. Usuário, notícia e UF precisam existir; referência inválida retorna `400`. A data é **fornecida pelo cliente** e também pode ser alterada no `PUT`. Cadastro e edição são de admin, que informa o `userId` da origem. O identificador da resposta se chama **`origemId`**.

### Corpo do POST e do PUT

```json
{
  "userId": "00000001-0000-0000-0000-000000000001",
  "newsId": "00000002-0000-0000-0000-000000000001",
  "ufId": "00000004-0000-0000-0000-000000000001",
  "date": "2026-10-21T15:00:00Z"
}
```

### Objeto de resposta

O mesmo formato é usado nos itens das listagens e nas respostas de cadastro, atualização e consulta.

```json
{
  "origemId": "00000006-0000-0000-0000-000000000001",
  "userId": "00000001-0000-0000-0000-000000000001",
  "newsId": "00000002-0000-0000-0000-000000000001",
  "ufId": "00000004-0000-0000-0000-000000000001",
  "date": "2026-10-21T15:00:00Z"
}
```

<a id="comentarios"></a>

## Comentários

| Método | Rota | Ação | Acesso | Respostas |
| --- | --- | --- | --- | --- |
| `GET` | `/api/Comments` | Listar | Público | `200` |
| `GET` | `/api/Comments/{id}` | Consultar por ID | Público | `200`, `404` |
| `POST` | `/api/Comments` | Cadastrar | Logado | `201`, `400` |
| `PUT` | `/api/Comments/{id}` | Atualizar | Dono ou admin | `200`, `400`, `404` |
| `DELETE` | `/api/Comments/{id}` | Excluir | Dono ou admin | `204`, `404` |

O comentário fica disponível imediatamente após o cadastro. `parentCommentId` aceita `null` para um comentário principal ou um GUID para uma resposta. A notícia precisa existir, e o comentário respondido precisa existir na mesma notícia; senão → `400`. Responder ao comentário de outra pessoa gera uma notificação `resposta` para ela. O autor é o usuário do token. A edição altera **somente** `text`: autor, notícia, comentário pai e data são preservados. Não há campos de status, aprovação ou moderação. A remoção usa o `DELETE` do CRUD e exclui em cascata denúncias e notificações vinculadas. Não há rota específica para listar comentários por notícia: o frontend pode filtrar o resultado de `GET /api/Comments` por `newsId`.

### Corpo do POST

```json
{
  "newsId": "00000002-0000-0000-0000-000000000001",
  "parentCommentId": null,
  "text": "Meu comentário sobre a notícia."
}
```

### Corpo do PUT

```json
{
  "text": "Meu comentário editado."
}
```

### Objeto de resposta

O mesmo formato é usado nos itens das listagens e nas respostas de cadastro, atualização e consulta.

```json
{
  "id": "00000003-0000-0000-0000-000000000001",
  "userId": "00000001-0000-0000-0000-000000000001",
  "newsId": "00000002-0000-0000-0000-000000000001",
  "parentCommentId": null,
  "text": "Meu comentário sobre a notícia.",
  "date": "2026-10-21T15:00:00Z",
  "author": {
    "id": "00000001-0000-0000-0000-000000000001",
    "name": "Maria Silva",
    "profilePicture": null
  }
}
```

`author` traz o nome e a foto de quem comentou, para o site não precisar consultar `/api/Users` (que exige login). Vem `null` se a conta do autor não existir mais.

<a id="denuncias"></a>

## Denúncias de comentários

| Método | Rota | Ação | Acesso | Respostas |
| --- | --- | --- | --- | --- |
| `GET` | `/api/CommentReports` | Listar | Admin | `200` |
| `GET` | `/api/CommentReports/{id}` | Consultar por ID | Admin | `200`, `404` |
| `GET` | `/api/CommentReports/by-comment/{commentId}` | Listar por comentário | Admin | `200` |
| `POST` | `/api/CommentReports` | Cadastrar | Logado | `201`, `400` |
| `PUT` | `/api/CommentReports/{id}` | Atualizar | Admin | `200`, `400`, `404` |
| `DELETE` | `/api/CommentReports/{id}` | Excluir | Admin | `204`, `404` |

Qualquer usuário logado denuncia; quem denuncia é o usuário do token. Consultar, editar e apagar denúncias é moderação (admin), e a edição altera só `reason`. O comentário precisa existir. `reason` é obrigatório e não aceita apenas espaços. A data é definida pelo servidor no cadastro e preservada na atualização. Registrar uma denúncia não exclui automaticamente o comentário; a exclusão é feita pelo CRUD de comentários.

### Corpo do POST

```json
{
  "commentId": "00000003-0000-0000-0000-000000000001",
  "reason": "Conteúdo ofensivo."
}
```

### Corpo do PUT (admin)

```json
{
  "reason": "Spam."
}
```

### Objeto de resposta

O mesmo formato é usado nos itens das listagens e nas respostas de cadastro, atualização e consulta.

```json
{
  "id": "00000007-0000-0000-0000-000000000001",
  "commentId": "00000003-0000-0000-0000-000000000001",
  "userId": "00000001-0000-0000-0000-000000000001",
  "reason": "Conteúdo ofensivo.",
  "date": "2026-10-21T15:00:00Z"
}
```

<a id="notificacoes"></a>

## Notificações

| Método | Rota | Ação | Acesso | Respostas |
| --- | --- | --- | --- | --- |
| `GET` | `/api/Notifications` | Listar | Admin | `200` |
| `GET` | `/api/Notifications/{id}` | Consultar por ID | Destinatário ou admin | `200`, `404` |
| `GET` | `/api/Notifications/by-user/{userId}` | Listar por usuário | Destinatário ou admin | `200` |
| `POST` | `/api/Notifications` | Cadastrar | Admin | `201`, `400` |
| `PUT` | `/api/Notifications/{id}` | Atualizar | Admin | `200`, `400`, `404` |
| `DELETE` | `/api/Notifications/{id}` | Excluir | Admin | `204`, `404` |
| `PATCH` | `/api/Notifications/{id}/read` | Marcar como lida | Destinatário ou admin | `200`, `404` |
| `PATCH` | `/api/Notifications/by-user/{userId}/read` | Marcar todas como lidas | Destinatário ou admin | `200`, `403` |

**Automáticas:** a API cria a notificação quando alguém responde (`type: "resposta"`) ou curte (`type: "curtida"`)
um comentário de outra pessoa; agir sobre o próprio comentário não notifica. Enquanto a notificação não é lida, novos
eventos do mesmo tipo no mesmo comentário somam em `quantity` em vez de criar outra. `commentId` é sempre o
comentário de quem recebe. As listas vêm da mais recente para a mais antiga (`updatedAt`).
`PATCH /by-user/{userId}/read` não recebe corpo e devolve `{ "updated": 3 }`.

Admin também pode criar e manter notificações manualmente. Cada usuário lê (`/by-user/{seuId}` ou `/{id}`) e marca como lidas somente as próprias; acessar as de outra pessoa → `403`. Usuário e comentário precisam existir. `type` é uma string obrigatória com até 50 caracteres; `resposta` é um exemplo, não uma enumeração fechada. `quantity` é inteiro de 1 até 2147483647, com padrão 1 quando omitido. `isRead` tem padrão `false`. `updatedAt` é definido pelo servidor ao cadastrar, atualizar ou marcar como lida. `PATCH /{id}/read` não recebe corpo e devolve a notificação completa com `isRead: true`.

### Corpo do POST e do PUT

```json
{
  "userId": "00000001-0000-0000-0000-000000000001",
  "commentId": "00000003-0000-0000-0000-000000000001",
  "type": "resposta",
  "quantity": 1,
  "isRead": false
}
```

### Objeto de resposta

O mesmo formato é usado nos itens das listagens e nas respostas de cadastro, atualização e consulta.

```json
{
  "id": "00000008-0000-0000-0000-000000000001",
  "userId": "00000001-0000-0000-0000-000000000001",
  "commentId": "00000003-0000-0000-0000-000000000001",
  "type": "resposta",
  "quantity": 1,
  "isRead": false,
  "updatedAt": "2026-10-21T15:00:00Z"
}
```

<a id="fontes"></a>

## Fontes consultadas

| Método | Rota | Ação | Acesso | Respostas |
| --- | --- | --- | --- | --- |
| `GET` | `/api/ConsultedSources` | Listar | Público | `200` |
| `GET` | `/api/ConsultedSources/{id}` | Consultar por ID | Público | `200`, `404` |
| `GET` | `/api/ConsultedSources/by-news/{newsId}` | Listar por notícia | Público | `200` |
| `POST` | `/api/ConsultedSources` | Cadastrar | Admin | `201`, `400` |
| `PUT` | `/api/ConsultedSources/{id}` | Atualizar | Admin | `200`, `400`, `404` |
| `DELETE` | `/api/ConsultedSources/{id}` | Excluir | Admin | `204`, `404` |

A notícia precisa existir. `url` é obrigatória, deve ser uma URL absoluta HTTP/HTTPS e ter até 2048 caracteres. `summary` é obrigatório e não aceita apenas espaços. O recurso não possui campo de data.

### Corpo do POST e do PUT

```json
{
  "newsId": "00000002-0000-0000-0000-000000000001",
  "url": "https://example.com/noticia",
  "summary": "Resumo da fonte consultada."
}
```

### Objeto de resposta

O mesmo formato é usado nos itens das listagens e nas respostas de cadastro, atualização e consulta.

```json
{
  "id": "00000009-0000-0000-0000-000000000001",
  "newsId": "00000002-0000-0000-0000-000000000001",
  "url": "https://example.com/noticia",
  "summary": "Resumo da fonte consultada."
}
```

<a id="similares"></a>

## Notícias similares

| Método | Rota | Ação | Acesso | Respostas |
| --- | --- | --- | --- | --- |
| `GET` | `/api/SimilarNews/by-news/{newsId}` | Listar por notícia | Público | `200` |
| `GET` | `/api/SimilarNews/{newsId}/{similarNewsId}` | Consultar por ID | Público | `200`, `404` |
| `POST` | `/api/SimilarNews` | Cadastrar | Admin | `201`, `400`, `409` |
| `PUT` | `/api/SimilarNews/{newsId}/{similarNewsId}` | Atualizar | Admin | `200`, `400`, `404` |
| `DELETE` | `/api/SimilarNews/{newsId}/{similarNewsId}` | Excluir | Admin | `204`, `404` |

As duas notícias precisam existir e devem ser distintas. `similarity` é um número decimal entre 0 e 1, inclusive. A chave é o par **`newsId` + `similarNewsId`**, sem `id` separado. Os pares são direcionais: A → B e B → A são registros diferentes. Repetir o mesmo par retorna `409`. O `PUT` altera somente `similarity`; a data é definida pelo servidor no cadastro e na atualização. Não há `GET /api/SimilarNews` para listar todas as relações; use `/by-news/{newsId}`.

### Corpo do POST

```json
{
  "newsId": "00000002-0000-0000-0000-000000000001",
  "similarNewsId": "00000010-0000-0000-0000-000000000001",
  "similarity": 0.85
}
```

### Corpo do PUT

```json
{
  "similarity": 0.9
}
```

### Objeto de resposta

O mesmo formato é usado nos itens das listagens e nas respostas de cadastro, atualização e consulta.

```json
{
  "newsId": "00000002-0000-0000-0000-000000000001",
  "similarNewsId": "00000010-0000-0000-0000-000000000001",
  "similarity": 0.85,
  "date": "2026-10-21T15:00:00Z"
}
```

<a id="curtidas-noticias"></a>

## Curtidas de notícias

| Método | Rota | Ação | Acesso | Respostas |
| --- | --- | --- | --- | --- |
| `GET` | `/api/news-likes/by-news/{newsId}` | Listar por notícia | Logado | `200` |
| `POST` | `/api/news-likes` | Cadastrar | Logado | `201`, `400`, `409` |
| `DELETE` | `/api/news-likes/{newsId}/{userId}` | Excluir | Dono (somente o próprio usuário) | `204`, `404` |

`/api/news-likes/noticia/{newsId}` é o nome antigo da mesma rota e continua respondendo. Notícia inexistente → `400`.
Quem curte é o usuário do token; o corpo do `POST` traz só `newsId`. Cada curtida usa a chave composta `userId` + `newsId`. No `DELETE`, só o próprio usuário remove a própria curtida; nem admin remove curtida de outra pessoa. Duplicidade retorna `409`; não há `PUT`, identificador próprio ou rota para consultar todas as curtidas. No `DELETE`, o identificador da notícia vem **antes** do identificador do usuário. A listagem contém as curtidas, sem campo agregado de quantidade; conte os elementos do array para obter o total.

### Corpo do POST

```json
{
  "newsId": "00000002-0000-0000-0000-000000000001"
}
```

### Objeto de resposta

O mesmo formato é usado nos itens das listagens e nas respostas de cadastro e consulta.

```json
{
  "userId": "00000001-0000-0000-0000-000000000001",
  "newsId": "00000002-0000-0000-0000-000000000001"
}
```

<a id="curtidas-comentarios"></a>

## Curtidas de comentários

| Método | Rota | Ação | Acesso | Respostas |
| --- | --- | --- | --- | --- |
| `GET` | `/api/comment-likes/by-comment/{commentId}` | Listar por comentário | Logado | `200` |
| `POST` | `/api/comment-likes` | Cadastrar | Logado | `201`, `400`, `409` |
| `DELETE` | `/api/comment-likes/{commentId}/{userId}` | Excluir | Dono (somente o próprio usuário) | `204`, `404` |

`/api/comment-likes/comentario/{commentId}` é o nome antigo da mesma rota e continua respondendo. Comentário inexistente → `400`.
Curtir o comentário de outra pessoa gera uma notificação `curtida` para ela.
Quem curte é o usuário do token; o corpo do `POST` traz só `commentId`. Cada curtida usa a chave composta `userId` + `commentId`. No `DELETE`, só o próprio usuário remove a própria curtida; nem admin remove curtida de outra pessoa. Duplicidade retorna `409`; não há `PUT`, identificador próprio ou rota para consultar todas as curtidas. No `DELETE`, o identificador do comentário vem **antes** do identificador do usuário. A listagem contém as curtidas, sem campo agregado de quantidade.

### Corpo do POST

```json
{
  "commentId": "00000003-0000-0000-0000-000000000001"
}
```

### Objeto de resposta

O mesmo formato é usado nos itens das listagens e nas respostas de cadastro e consulta.

```json
{
  "userId": "00000001-0000-0000-0000-000000000001",
  "commentId": "00000003-0000-0000-0000-000000000001"
}
```

<a id="contagem-curtidas"></a>

## Contagem de curtidas

| Método | Rota | Ação | Acesso | Respostas |
| --- | --- | --- | --- | --- |
| `GET` | `/api/like-counts?newsIds={id}&newsIds={id}&commentIds={id}` | Contar curtidas em lote | Público | `200`, `400` |

Repita `newsIds` e `commentIds` na query, um por ID. A resposta traz os totais **na mesma ordem e com o mesmo tamanho**
das listas enviadas, com `0` para quem não tem curtida. As duas listas juntas aceitam até 150 IDs; acima disso → `400`.

```json
{
  "newsCounts": [3, 0, 12],
  "commentCounts": [1]
}
```

<a id="erros-e-codigos-http"></a>

## Erros e códigos HTTP

As tabelas de rotas mostram os retornos declarados pelos controllers. Erros de
JSON, conversão de tipos ou validação automática podem retornar `400` mesmo em
rotas que não declaram esse código. Exceções de persistência não tratadas podem
retornar `500`, por exemplo ao excluir registros protegidos por chave estrangeira.
Todo erro `400`, `401` e `403` tratado pela API usa o formato `{ "error": "..." }`, inclusive
JSON inválido e validação de campos.

| Código | Tratamento no frontend |
| --- | --- |
| `200` | Ler o objeto ou array JSON. |
| `201` | Ler o objeto criado; `Location` aponta para uma consulta do recurso. |
| `204` | Operação concluída, sem corpo. |
| `400` | Conferir corpo, tipos e validações do recurso. E-mail duplicado também usa esse código. |
| `401` | Sem token, token expirado ou inválido: descartar o token e pedir login. O cabeçalho `WWW-Authenticate` traz `invalid_token` quando o token expirou ou foi recusado. |
| `403` | Logado, mas sem permissão (recurso de outra pessoa ou rota de admin). Não peça login de novo. |
| `404` | Registro ausente, rota inexistente ou GUID inválido no caminho. |
| `409` | Conflito: UF duplicada/vinculada, curtida duplicada ou par de notícias similares repetido. |
| `429` | Tentativas de login demais. Aguarde os segundos de `Retry-After`. |
| `500` | Falha interna; o corpo não tem um formato de erro estável. |

Erros de negócio tratados pelos controllers usam este formato (exemplo):

```json
{
  "error": "Usuário não encontrado."
}
```

Quando mais de um campo falha, as mensagens vêm juntas na mesma frase:

```json
{
  "error": "O título é obrigatório. O texto é obrigatório."
}
```

Respostas `401` sem corpo (token ausente ou vencido) e `500` não seguem esse formato.

<a id="exemplo-de-consumo-com-fetch"></a>

## Exemplo de consumo com fetch

```js
const API_BASE_URL = "https://localhost:62230";

async function apiRequest(path, { method = "GET", body, token } = {}) {
  const response = await fetch(`${API_BASE_URL}${path}`, {
    method,
    headers: {
      Accept: "application/json",
      ...(token ? { Authorization: `Bearer ${token}` } : {}),
      ...(body !== undefined ? { "Content-Type": "application/json" } : {}),
    },
    ...(body !== undefined ? { body: JSON.stringify(body) } : {}),
  });

  if (response.status === 204) return null;

  const text = await response.text();
  let data = null;
  if (text) {
    try { data = JSON.parse(text); }
    catch { data = text; }
  }

  if (!response.ok) {
    const message = data?.error || `Falha na API: HTTP ${response.status}`;
    const error = new Error(message);
    error.status = response.status;
    error.data = data;
    throw error;
  }

  return data;
}

const { accessToken } = await apiRequest("/api/Auth/login", {
  method: "POST",
  body: { email: "maria@example.com", password: "senha-de-exemplo" },
});
const comments = await apiRequest("/api/Comments");
// Rotas protegidas recebem o token; em 401, descarte o token e volte ao login.
// await apiRequest(`/api/Comments/${commentId}`, { method: "DELETE", token: accessToken });
// Use um ID real retornado pela API:
// await apiRequest(`/api/Comments/${commentId}`, { method: "DELETE" });
// await apiRequest(`/api/Notifications/${notificationId}/read`, { method: "PATCH" });
```

Para manter este guia, confira os contratos em
[`Controllers`](src/FnBook.API/Controllers),
[`DTOs`](src/FnBook.Application/DTOs) e
[`Services`](src/FnBook.Application/Services).
