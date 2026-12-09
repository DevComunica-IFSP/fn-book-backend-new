# Testes

## Como rodar

```bash
dotnet test tests/FnBook.AuthTests
dotnet run --project tests/FnBook.IntegrationTests
```

## `FnBook.AuthTests` (xUnit)

Sobe a API inteira em memória com `WebApplicationFactory` e um SQLite em memória, e chama as rotas por HTTP como o frontend chamaria.

| Arquivo | O que cobre |
|---|---|
| `Infrastructure/FnBookApiFactory.cs` | Sobe a API com chave JWT, emissor, público e CORS de teste; o limite de login fica fixo em 5 tentativas para os testes não dependerem do padrão. `CreateAdminAsync` cadastra uma conta e a promove pelo `Admin:Emails`. |
| `Infrastructure/FrontendClient.cs` | Imita o `api.js`: manda `Origin`, JSON em camelCase e `Authorization: Bearer` enquanto houver token. |
| `Infrastructure/ApiContracts.cs` | Rotas e formatos que o frontend espera. São separados dos DTOs de produção: se a API mudar um formato, o teste acusa. |
| `Infrastructure/TestData.cs` | Dados de teste e `Expect`, que mostra o corpo da resposta quando o status não é o esperado. |
| `Infrastructure/TestTokens.cs` | Monta tokens forjados (vencidos, sem assinatura, de outro emissor) para os testes de validação. |
| `Login/` | Login certo e errado, e-mail com maiúsculas e espaços, conta inativa, 429 com `Retry-After`. |
| `Jwt/` | Claims emitidas, validade, recusa de token alterado, vencido ou de outro emissor, configuração mínima da chave. |
| `Password/` | Hash com sal, formato do Identity V3, hashes antigos recusados sem erro. |
| `Registration/` | Cadastro, e-mail repetido, regras iguais no cadastro, edição e login, foto como link de até 500. |
| `Authorization/` | Rotas públicas e protegidas, dono contra outro usuário, ações de admin, verificação de notícia. |
| `Cors/` | Origem permitida e recusada, preflight. |
| `Flows/` | Jornadas completas da tela: cadastro → login → publicar → sessão vencida → novo login. |
| `Features/FrontendFeaturesTests.cs` | As funcionalidades trazidas do grupo do frontend: limite do título, data de nascimento, `views` e `shares` só com login e uma vez por usuário, notificações automáticas somadas, marcar todas como lidas só pelo dono, `like-counts` na ordem e com limite, resposta a comentário de outra notícia, curtir ou comentar o que não existe, rotas `by-news` e `noticia`. |
| `Features/BirthDateRuleTests.cs` | Teste unitário da regra da data: nula, 01/01/1900, hoje, 31/12/1899 e amanhã. |

## `FnBook.IntegrationTests` (programa executável)

Monta os serviços pela mesma injeção de dependência da API, com SQLite em memória e todas as migrations aplicadas. Cada `Check` é uma verificação, e o programa termina com o total.

- `MigrationChecks`: o histórico de migrations sobe num banco vazio e num banco no formato antigo, e o modelo não tem mudança pendente.
- Serviços e controllers: hash de senha, autor vindo do `Actor`, CRUD de categorias, curtidas, denúncias, fontes, notícias similares, apagar comentário em cascata, chaves estrangeiras.
- Funcionalidades novas: `views` e `shares` somados no banco uma vez por usuário, respostas e curtidas notificando o autor (e não quem age sobre o próprio comentário), respostas somadas, marcar todas como lidas e 403 para outro usuário, recusa de resposta a comentário de outra notícia e de comentário em notícia inexistente, contagem de curtidas na ordem pedida.
