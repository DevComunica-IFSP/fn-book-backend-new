# Permissões e erros

Regra do projeto: cada usuário controla o que é seu, e o admin controla os posts e a moderação.

## Fluxo

```
Requisição com Bearer token
│
├─ [Authorize] no controller          → sem token ou token inválido: 401
├─ [Authorize(Roles = Roles.Admin)]   → token sem role "admin": 403
├─ [AllowAnonymous] na ação            → libera leitura pública e o login
│
├─ Controller: User.ToActor()          → Actor(UserId do "sub", IsAdmin do "role")
├─ Service: actor.EnsureCanManage(dono) ou actor.EnsureIsOwner(dono)
│     └─ falhou → ForbiddenAccessException
│
└─ ApiExceptionFilter
      ArgumentException, ValidationException → 400 { error }
      UnauthorizedAccessException            → 401 { error }
      ForbiddenAccessException               → 403 { error }

Corpo JSON inválido ou DataAnnotation falhou antes do controller
└─ InvalidModelStateResponse.Create → 400 { error }
```

Não existe `FallbackPolicy`. Cada controller declara `[Authorize]` ou `[AllowAnonymous]`, e o teste `Todo_controller_declara_Authorize_ou_AllowAnonymous` falha se um controller novo esquecer.

## Linha a linha

### `Actor` (`Application/Security/Actor.cs`)

```csharp
public sealed record Actor(Guid UserId, bool IsAdmin)
```
Quem está fazendo a ação, já lido do token. Os serviços recebem isso em vez de `ClaimsPrincipal`, então não dependem de HTTP.

```csharp
public bool IsOwnerOf(Guid? ownerId) => ownerId.HasValue && ownerId.Value == UserId;
```
Dono de verdade. Registro sem dono (`createdBy` nulo, de dados antigos) não pertence a ninguém.

```csharp
public bool CanManage(Guid? ownerId) => IsAdmin || IsOwnerOf(ownerId);
```
Admin ou dono.

```csharp
public void EnsureCanManage(Guid? ownerId) { if (!CanManage(ownerId)) throw new ForbiddenAccessException(); }
```
Usado em editar e apagar notícia, comentário e usuário; ler e marcar notificações.

```csharp
public void EnsureIsOwner(Guid? ownerId) { if (!IsOwnerOf(ownerId)) throw new ForbiddenAccessException(); }
```
Só o próprio dono, nem o admin. Usado em descurtir: a curtida é um gesto da pessoa.

### `ClaimsPrincipalExtensions` (`API/Authentication/ClaimsPrincipalExtensions.cs`)

```csharp
public static Guid GetUserId(this ClaimsPrincipal principal) =>
    Guid.TryParse(principal.FindFirstValue(FnBookClaims.UserId), out var id)
        ? id
        : throw new UnauthorizedAccessException("O access token não identifica o usuário.");
```
Lê `sub`. Token válido mas sem `sub` vira 401.

```csharp
public static Actor ToActor(this ClaimsPrincipal principal) =>
    new(principal.GetUserId(), principal.IsInRole(Roles.Admin));
```
Monta o `Actor`. `IsInRole` lê a claim `role` porque `RoleClaimType = "role"`.

### `Roles` (`Application/Security/Roles.cs`)

`usuario` e `admin`. `Roles.IsValid` é usado em `PUT /api/Users/{id}/role`. O cadastro público sempre cria `usuario`, mesmo que o corpo mande outro valor.

### `ApiExceptionFilter` (`API/Errors/ApiExceptionFilter.cs`)

Converte as exceções de regra em respostas HTTP no formato `{ "error": "..." }`, sem `try/catch` em cada controller.

```csharp
var status = context.Exception switch
{
    ValidationException or ArgumentException => StatusCodes.Status400BadRequest,
    UnauthorizedAccessException => StatusCodes.Status401Unauthorized,
    ForbiddenAccessException => StatusCodes.Status403Forbidden,
    _ => (int?)null
};
```
Cada tipo de exceção tem um status. Qualquer outra exceção não é tratada aqui e vira 500.

```csharp
if (status is null) return;
context.Result = new ObjectResult(new { error = context.Exception.Message }) { StatusCode = status };
context.ExceptionHandled = true;
```
Usa a mensagem da exceção como texto do erro, por isso as mensagens dos serviços estão em português.

### `InvalidModelStateResponse.Create` (`API/Errors/InvalidModelStateResponse.cs`)

Antes, uma DataAnnotation que falhava devolvia o formato padrão do ASP.NET (`{ title, errors }`), com `title` em inglês. O `api.js` do frontend lê `error`, depois `title`, depois `errors`, então mostrava "One or more validation errors occurred." no lugar da mensagem real. Agora toda a API devolve `{ error }`.

```csharp
var messages = context.ModelState.Values
    .SelectMany(entry => entry.Errors)
    .Select(error => error.ErrorMessage)
    .Where(message => message.Length > 0)
    .Distinct()
    .ToList();
```
Junta as mensagens de todos os campos, sem vazias e sem repetidas.

```csharp
return new BadRequestObjectResult(new
{
    error = messages.Count > 0 ? string.Join(" ", messages) : "Requisição inválida."
});
```
400 com uma frase só. Se nenhuma mensagem veio, usa um texto genérico.

Ligado em `Program.cs`:
```csharp
builder.Services.AddControllers(options => options.Filters.Add<ApiExceptionFilter>())
    .ConfigureApiBehaviorOptions(options => options.InvalidModelStateResponseFactory = InvalidModelStateResponse.Create);
```

### `AdminBootstrapper` (`Infrastructure/Security/AdminBootstrapper.cs`)

Promove a admin as contas cujos e-mails estão em `Admin:Emails`. Roda na inicialização da API, depois das migrations.

```csharp
var emails = configuredEmails.Select(UserRules.NormalizeEmail).Where(e => e.Length > 0).Distinct().ToList();
if (emails.Count == 0) return 0;
```
Normaliza como o cadastro e ignora vazios.

```csharp
return await db.Users
    .Where(u => emails.Contains(u.Email) && u.UserType != Roles.Admin)
    .ExecuteUpdateAsync(s => s.SetProperty(u => u.UserType, Roles.Admin).SetProperty(u => u.UpdatedAt, now), cancellationToken);
```
Um `UPDATE` direto no banco, só para quem ainda não é admin. Devolve quantas contas mudaram, e o `Program.cs` registra isso no log.

A conta precisa existir antes: cadastre e reinicie a API. Tirar o e-mail da lista não rebaixa a conta; para isso use `PUT /api/Users/{id}/role`.

## Quem pode o quê

| Recurso | Ler | Criar | Editar | Apagar |
|---|---|---|---|---|
| Notícia | todos | logado | dono ou admin | dono ou admin |
| Verificação da notícia | todos (no objeto) | admin | admin | — |
| Visualização e compartilhamento | — | logado, uma vez por usuário, para sempre | — | — |
| Comentário | todos | logado | dono ou admin | dono ou admin |
| Curtida | logado | logado | — | só o dono |
| Contagem de curtidas | todos, sem login | — | — | — |
| Notificação | dono ou admin | automática (ou admin) | admin | admin |
| Marcar como lida (uma ou todas) | — | — | dono ou admin | — |
| Denúncia | admin | logado | admin | admin |
| Usuário | logado (completo só para o dono ou admin; os outros veem o perfil público) | todos | dono ou admin | dono ou admin |
| Perfil (`role`) | — | — | admin | — |
| Categoria, UF, fonte consultada, notícia similar | todos | admin | admin | admin |
| Origem da notícia | logado | admin | admin | admin |
