# FnBook.AuthTests

Testes xUnit de **autenticação, JWT e autorização** da API FnBook.

Os testes sobem a API real em memória (`WebApplicationFactory`): `Program.cs`, middlewares,
CORS, JwtBearer, controllers, EF Core e as migrations completas, com um SQLite em memória
isolado por classe de teste. O banco local (`fnbook.db`) **não é tocado**.

As requisições são feitas por um `FrontendClient`, que se comporta como a SPA em
`http://localhost:5173`: envia `Origin`, usa JSON camelCase, guarda o `accessToken`
e o manda como `Authorization: Bearer`.

> **Os testes descrevem o comportamento esperado, não o atual.**
> Quando o código de produção tem uma falha, o teste **falha**. A lista de falhas
> conhecidas e a refatoração sugerida estão em [`AUTH_TEST_REPORT.md`](../../AUTH_TEST_REPORT.md).

## Rodar

```bash
dotnet test tests/FnBook.AuthTests
```

Por área:

```bash
dotnet test tests/FnBook.AuthTests --filter "Area=Login"
```

Áreas: `Cadastro`, `Login`, `JWT`, `Senha`, `Autorizacao`, `CORS`, `Fluxo`, `Hardening`.

## Estrutura

```
Infrastructure/
  FnBookApiFactory.cs   API em memória + SQLite isolado + acesso ao banco nos testes
  FrontendClient.cs     cliente HTTP que imita o frontend (Origin, Bearer, JSON)
  ApiContracts.cs       rotas e contratos JSON vistos pelo frontend
  TestTokens.cs         forja tokens (expirado, outra chave, alg none, adulterado)
  TestData.cs           dados de teste e asserções com mensagem legível
Registration/           POST /api/Users
Login/                  POST /api/Auth/login (+ força bruta, em classe separada)
Jwt/                    emissão, validação e configuração do token
Password/               PasswordHashService (PBKDF2 / Identity V3)
Authorization/          rotas públicas x protegidas, dono do recurso, autor vindo do token
Cors/                   preflight e cabeçalhos para o navegador
Flows/                  jornadas completas do frontend, passo a passo
```
