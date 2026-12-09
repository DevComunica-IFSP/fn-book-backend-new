# Login

## Fluxo

```
POST /api/Auth/login  { email, password }
│
├─ 1. ASP.NET lê o JSON em LoginRequestDto e valida [UserEmail] e [Required]/[StringLength] da senha
│     └─ inválido → InvalidModelStateResponse.Create → 400 { error }
│
├─ 2. AuthController.Login
│     └─ pega o IP do cliente e chama AuthenticationService.LoginAsync
│
├─ 3. AuthenticationService.LoginAsync
│     ├─ UserRules.NormalizeEmail
│     ├─ ILoginThrottle.GetLockout          (MemoryLoginThrottle)
│     ├─ IUserRepository.GetByEmailAsync    (UserRepository, EF Core)
│     ├─ IPasswordHashService.Verify        (PasswordHashService, PBKDF2 do ASP.NET Identity)
│     ├─ ILoginThrottle.RegisterFailure  ou  ILoginThrottle.Reset
│     ├─ IAccessTokenService.CreateToken    (JwtAccessTokenService)
│     └─ UserMapping.ToResponseDto
│
└─ 4. AuthController.Login converte o LoginResult em 200, 401 ou 429

Requisições seguintes: Authorization: Bearer <accessToken>
└─ JwtBearer (AuthenticationRegistration) valida assinatura, emissor, público e validade
   └─ ClaimsPrincipalExtensions.ToActor monta o Actor a partir das claims "sub" e "role"
```

## Dependências

| Classe | Recebe | Registrada em |
|---|---|---|
| `AuthController` | `IAuthenticationService` | `AuthenticationRegistration.AddFnBookAuthentication` (scoped) |
| `AuthenticationService` | `IUserRepository`, `IPasswordHashService`, `IAccessTokenService`, `ILoginThrottle` | idem |
| `JwtAccessTokenService` | `IOptions<JwtOptions>` (seção `Jwt`) | idem (singleton) |
| `MemoryLoginThrottle` | `IMemoryCache`, `TimeProvider`, `IOptions<LoginThrottleOptions>` (seção `Login`) | `DependencyInjection.AddInfrastructure` (singleton) |
| `PasswordHashService` | nada | `DependencyInjection.AddInfrastructure` (scoped) |
| `UserRepository` | `AppDbContext` | `DependencyInjection.AddInfrastructure` (scoped) |

`JwtOptions.Validate()` roda na inicialização: sem `Jwt:SigningKey` com pelo menos 32 bytes a API não sobe.

## Linha a linha

### `LoginRequestDto` (`Application/DTOs/AuthenticationDto.cs`)

```csharp
[UserEmail]
public string Email { get; init; } = string.Empty;
```
Mesma regra de e-mail do cadastro: obrigatório, até 255 caracteres, formato válido. Falhou: 400 antes de chegar ao controller.

```csharp
[Required]
[StringLength(UserRules.PasswordMaxLength)]
public string Password { get; init; } = string.Empty;
```
No login a senha só precisa existir e ter até 128 caracteres. A regra de senha nova (mínimo 8) não vale aqui, para não revelar a política e para contas antigas continuarem entrando.

### `AuthController.Login` (`API/Controllers/AuthController.cs`)

```csharp
[AllowAnonymous]
[HttpPost("login")]
```
O controller inteiro é `[Authorize]`; o login é a exceção, porque quem chama ainda não tem token.

```csharp
var clientAddress = HttpContext.Connection.RemoteIpAddress?.ToString();
```
IP de quem chamou. Entra na chave do limite de tentativas, para um atacante não bloquear a conta de outra pessoa de outro IP.

```csharp
switch (await _authenticationService.LoginAsync(request, clientAddress))
```
O serviço não conhece HTTP: devolve um `LoginResult`, e o controller escolhe o status.

```csharp
case LoginResult.Succeeded success:
    return Ok(success.Response);
```
200 com `accessToken`, `tokenType`, `issuedAtUtc`, `expiresAtUtc` e `user`.

```csharp
case LoginResult.LockedOut lockedOut:
    Response.Headers.RetryAfter = Math.Ceiling(lockedOut.RetryAfter.TotalSeconds).ToString("0");
    return StatusCode(StatusCodes.Status429TooManyRequests,
        new { error = "Muitas tentativas de login. Tente novamente mais tarde" });
```
Bloqueado: 429 com o cabeçalho `Retry-After` em segundos, arredondado para cima. O frontend lê esse cabeçalho (`ApiError.retryAfter`).

```csharp
default:
    return Unauthorized(new { error = "Email ou senha inválidos" });
```
E-mail inexistente, senha errada e conta inativa dão a mesma mensagem, para não revelar quais e-mails existem.

### `AuthenticationService.LoginAsync` (`Application/Services/AuthenticationService.cs`)

```csharp
private static string? _dummyHash;
```
Um hash de uma senha aleatória, criado uma vez. É usado quando o e-mail não existe, para o tempo de resposta ser o mesmo de uma senha errada (o PBKDF2 com 210 mil iterações é a parte lenta).

```csharp
ArgumentNullException.ThrowIfNull(request);
```
Proteção para chamadas diretas ao serviço; pelo HTTP o corpo nunca chega nulo.

```csharp
var email = UserRules.NormalizeEmail(request.Email);
```
Tira espaços das pontas e passa para minúsculas. O cadastro grava assim, então `Maria@X.com ` encontra `maria@x.com`.

```csharp
if (email.Length == 0 || string.IsNullOrWhiteSpace(request.Password))
    return new LoginResult.InvalidCredentials();
```
Segunda barreira para chamadas fora do HTTP. Não conta como tentativa errada.

```csharp
var throttleKey = $"{email}|{clientAddress}";
if (_loginThrottle.GetLockout(throttleKey) is { } retryAfter)
    return new LoginResult.LockedOut(retryAfter);
```
A chave é e-mail + IP. Se ela já errou o limite (`Login:MaxFailedAttempts`, padrão 10) dentro da janela (`Login:LockoutMinutes`, padrão 15), devolve o tempo que falta, sem nem consultar o banco.

```csharp
var user = await _userRepository.GetByEmailAsync(email);
```
Busca o usuário pelo e-mail já normalizado. Pode voltar `null`.

```csharp
var hash = user?.PasswordHash ?? (_dummyHash ??= _passwordHashService.Hash(Guid.NewGuid().ToString()));
```
Usa o hash do usuário ou, se ele não existe, o hash falso. O `??=` cria o hash falso só na primeira vez.

```csharp
var passwordMatches = _passwordHashService.Verify(hash, request.Password);
```
Sempre verifica, mesmo sem usuário: o custo é igual nos dois casos.

```csharp
if (user is null || !user.IsActive || !passwordMatches)
{
    _loginThrottle.RegisterFailure(throttleKey);
    return new LoginResult.InvalidCredentials();
}
```
Qualquer motivo de falha soma uma tentativa errada e devolve o mesmo resultado.

```csharp
_loginThrottle.Reset(throttleKey);
```
Acertou: zera o contador dessa chave.

```csharp
var token = _accessTokenService.CreateToken(user);
```
Gera o JWT (próxima seção).

```csharp
return new LoginResult.Succeeded(new LoginResponseDto(
    token.Token, "Bearer", token.IssuedAtUtc, token.ExpiresAtUtc, user.ToResponseDto()));
```
Monta a resposta. `user.ToResponseDto()` nunca inclui o hash da senha; inclui `birthDate` e `profilePicture`, que a tela de perfil usa.

### `MemoryLoginThrottle` (`Infrastructure/Security/MemoryLoginThrottle.cs`)

Guarda, por chave, quantas senhas erradas houve e quando a janela termina. Fica na memória do processo: serve para uma instância da API. Com várias instâncias, precisaria de um armazenamento compartilhado.

```csharp
private sealed class Counter { public int Failures; public DateTimeOffset WindowEndsAt; }
```
Contador de uma chave.

```csharp
private readonly Lock _gate = new();
```
Trava para duas requisições simultâneas não perderem uma contagem.

```csharp
private static string CacheKey(string key) => $"login-throttle:{key}";
```
Prefixo para não colidir com outras entradas do `IMemoryCache`.

`GetLockout(key)`:
```csharp
if (!_cache.TryGetValue(CacheKey(key), out Counter? counter) || counter is null)
    return null;
```
Sem registro: pode tentar.
```csharp
var remaining = counter.WindowEndsAt - _clock.GetUtcNow();
return counter.Failures >= _options.MaxFailedAttempts && remaining > TimeSpan.Zero ? remaining : null;
```
Bloqueia só se atingiu o limite e a janela ainda não acabou. Devolve o tempo restante, que vira o `Retry-After`.

`RegisterFailure(key)`:
```csharp
if (!_cache.TryGetValue(CacheKey(key), out Counter? counter) || counter is null || counter.WindowEndsAt <= now)
    counter = new Counter();
```
Sem contador, ou com a janela vencida: começa do zero.
```csharp
counter.Failures++;
counter.WindowEndsAt = now + window;
_cache.Set(CacheKey(key), counter, counter.WindowEndsAt);
```
Soma uma falha, empurra o fim da janela e faz a entrada expirar sozinha no fim dela.

`Reset(key)` remove a entrada.

`TimeProvider` vem por injeção para os testes poderem avançar o relógio.

### `PasswordHashService.Verify` (`Infrastructure/Security/PasswordHashService.cs`)

```csharp
private readonly PasswordHasher<User> _hasher = new(Options.Create(new PasswordHasherOptions
{
    CompatibilityMode = PasswordHasherCompatibilityMode.IdentityV3,
    IterationCount = 210_000
}));
```
O mesmo hasher do ASP.NET Identity: PBKDF2 com HMAC-SHA512, sal aleatório e 210 mil iterações.

```csharp
if (string.IsNullOrEmpty(hash) || string.IsNullOrEmpty(password)) return false;
```
Hash vazio nunca confere.

```csharp
return _hasher.VerifyHashedPassword(null!, hash, password) != PasswordVerificationResult.Failed;
```
Aceita `Success` e `SuccessRehashNeeded`.

```csharp
catch (FormatException) { return false; }
```
Hash em formato desconhecido (por exemplo, senha antiga gravada em Base64) não derruba o login: só não confere.

### `JwtAccessTokenService.CreateToken` (`Infrastructure/Security/JwtAccessTokenService.cs`)

```csharp
var issuedAt = DateTime.UtcNow;
var expiresAt = issuedAt.AddMinutes(_options.ExpirationMinutes);
```
Emissão agora; validade de `Jwt:ExpirationMinutes` (padrão 30).

```csharp
new(FnBookClaims.UserId, user.Id.ToString()),
new(FnBookClaims.Email, user.Email),
new(FnBookClaims.Name, user.Name),
new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
new(JwtRegisteredClaimNames.Iat, ...)
```
Claims curtas do padrão JWT: `sub` (id), `email`, `name`, `jti` (id único do token) e `iat` (emissão). A API lê a identidade sempre de `sub`.

```csharp
if (!string.IsNullOrWhiteSpace(user.UserType))
    claims.Add(new Claim(FnBookClaims.Role, user.UserType));
```
O perfil (`usuario` ou `admin`) vai em `role`. É dele que sai `[Authorize(Roles = Roles.Admin)]` e `Actor.IsAdmin`.

```csharp
var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_options.SigningKey));
var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
```
Assinatura HS256 com a chave da configuração.

```csharp
var securityToken = new JwtSecurityToken(issuer, audience, claims, notBefore: issuedAt, expires: expiresAt, signingCredentials);
var token = new JwtSecurityTokenHandler().WriteToken(securityToken);
return new AccessTokenDto(token, issuedAt, expiresAt);
```
Monta, serializa e devolve o token com as datas que o frontend guarda (`expiresAtUtc` decide quando a sessão local acaba).

### Validação do token nas requisições seguintes (`API/Authentication/AuthenticationRegistration.cs`)

```csharp
options.MapInboundClaims = false;
```
Mantém os nomes curtos (`sub`, `role`) em vez de trocar por URLs do .NET.

```csharp
ValidateIssuer = true, ValidIssuer = jwtOptions.Issuer,
ValidateAudience = true, ValidAudience = jwtOptions.Audience,
ValidateIssuerSigningKey = true, IssuerSigningKey = ...,
ValidateLifetime = true, RequireExpirationTime = true, RequireSignedTokens = true,
ValidAlgorithms = new[] { SecurityAlgorithms.HmacSha256 },
ClockSkew = TimeSpan.FromSeconds(30),
```
Recusa token de outro emissor ou público, sem assinatura, com outro algoritmo ou vencido. Tolera 30 segundos de diferença de relógio.

```csharp
NameClaimType = FnBookClaims.Name,
RoleClaimType = FnBookClaims.Role
```
`User.Identity.Name` lê `name`; `User.IsInRole("admin")` lê `role`.

### `GET /api/Auth/me`

```csharp
public IActionResult GetCurrentUser() => Ok(new AuthenticatedUserDto(
    User.GetUserId(),
    User.FindFirst(FnBookClaims.Name)?.Value ?? string.Empty,
    User.FindFirst(FnBookClaims.Email)?.Value ?? string.Empty,
    User.FindFirst(FnBookClaims.Role)?.Value ?? string.Empty));
```
Não consulta o banco: devolve o que está no token. Serve para o frontend confirmar que a sessão ainda vale.

## Resultados

| Situação | Status | Corpo |
|---|---|---|
| Credenciais certas, conta ativa | 200 | `LoginResponseDto` |
| E-mail vazio ou mal formado, senha vazia | 400 | `{ "error": "..." }` |
| E-mail inexistente, senha errada ou conta inativa | 401 | `{ "error": "Email ou senha inválidos" }` |
| Limite de tentativas atingido | 429 + `Retry-After` | `{ "error": "Muitas tentativas de login..." }` |
| Rota protegida sem token ou com token vencido | 401 | vazio |

Logout não existe no servidor: o JWT não tem estado, então o frontend apaga o token da `sessionStorage`.
