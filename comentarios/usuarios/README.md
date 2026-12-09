# Usuários: cadastro e perfil

## Fluxo

```
POST /api/Users            (anônimo)      → UsersController.Create → UserService.CreateAsync
PUT  /api/Users/{id}       (dono ou admin) → UsersController.Update → UserService.UpdateAsync
PUT  /api/Users/{id}/role  (admin)         → UsersController.UpdateRole → UserService.UpdateRoleAsync

UserService.CreateAsync
├─ DtoValidator.Validate(dto)                 [Required], [UserEmail], [NewPassword], foto ≤ 500, [BirthDate]
├─ dto.ToEntity()                              nome sem espaços nas pontas, e-mail normalizado, perfil "usuario"
├─ IUserRepository.ExistsByEmailAsync          e-mail repetido → ValidationException → 400
├─ IPasswordHashService.Hash                   PBKDF2
└─ IUserRepository.CreateAsync → ToResponseDto

UserService.UpdateAsync
├─ actor.EnsureCanManage(id)                   outro usuário → 403
├─ DtoValidator.Validate(dto)
├─ IUserRepository.GetByIdAsync                não existe → 404
├─ IUserRepository.ExistsByEmailAsync(email, id)  e-mail de outra conta → 400
└─ user.ApplyUpdate(dto) → UpdateAsync → ToResponseDto
```

## Dependências

`UserService` recebe `IUserRepository` e `IPasswordHashService`, ambos registrados em `DependencyInjection.AddInfrastructure`.

## Regras (`Application/Validation`)

### `UserRules`

```csharp
public const int NameMaxLength = 200;
public const int EmailMaxLength = 255;
public const int PasswordMinLength = 8;
public const int PasswordMaxLength = 128;
public const int ProfilePictureMaxLength = 500;
```
Os mesmos limites das colunas do banco. No SQLite o tamanho não é imposto; no SQL Server (Azure) é, então a API recusa antes com 400.

```csharp
public static string NormalizeEmail(string? email) => (email ?? string.Empty).Trim().ToLowerInvariant();
```
Forma única do e-mail: sem espaços nas pontas e em minúsculas. Todo e-mail passa por aqui antes de ser gravado ou consultado, então `Ana@X.com` e `ana@x.com` são a mesma conta.

### `UserEmailAttribute`

Obrigatório, até 255 caracteres, sem espaço no meio e no formato de e-mail. Usado no cadastro, na edição e no login.

### `NewPasswordAttribute`

Senha nova: obrigatória, não pode ser só espaços, de 8 a 128 caracteres. O login não usa esta regra (ver [login](../login/README.md)).

### `BirthDateAttribute`

```csharp
private static readonly DateOnly Earliest = new(1900, 1, 1);
```
Data mais antiga aceita.

```csharp
value is not DateOnly date || (date >= Earliest && date <= DateOnly.FromDateTime(DateTime.UtcNow))
    ? ValidationResult.Success
    : new ValidationResult("A data de nascimento deve estar entre 01/01/1900 e hoje.", ...);
```
Sem data (`null`) é válido, porque o campo é opcional. Com data, ela precisa estar entre 1900 e hoje. "Hoje" é em UTC; no Brasil o dia UTC começa antes, então a data de hoje do usuário sempre passa.

### `DtoValidator`

```csharp
public static void Validate(object dto) =>
    Validator.ValidateObject(dto, new ValidationContext(dto), validateAllProperties: true);
```
Aplica as DataAnnotations também dentro do serviço, para a regra valer igual quando o serviço é chamado sem HTTP (testes de integração e ferramenta de migração). Falhou: `ValidationException` → 400.

## Data de nascimento

O frontend envia `birthDate` no `PUT /api/Users/{id}` como `"AAAA-MM-DD"` ou `null`.

| Camada | O que mudou |
|---|---|
| `User.BirthDate` (`DateOnly?`) | nova propriedade da entidade |
| `AppDbContext` | coluna `data_nascimento` na tabela `Usuario` |
| Migration `AddBirthDateSharesAndNewsInteractions` | `ALTER TABLE Usuario ADD data_nascimento` (nula) |
| `CreateUserDto`, `UpdateUserDto` | `[BirthDate] DateOnly? BirthDate` |
| `UserResponseDto` | devolve `birthDate`; o login também, porque usa esse DTO |
| `UserMapping` | copia o campo em `ToResponseDto`, `ToEntity` e `ApplyUpdate` |

`PublicUserDto` não tem a data: ela é dado pessoal e só o dono e o admin a veem.

`DateOnly` vira `"2001-05-20"` no JSON, o mesmo formato do `<input type="date">`. A tela de perfil usa `user.birthDate?.slice(0, 10)` e continua funcionando.

## Foto de perfil

É um link de até 500 caracteres. Imagem em Base64 passa disso e recebe 400 com "A foto de perfil deve ser um link com até 500 caracteres.".

## Resultados

| Situação | Status |
|---|---|
| Cadastro válido | 201 |
| Campo inválido, e-mail repetido, data fora do intervalo | 400 `{ error }` |
| Editar outra conta sem ser admin | 403 |
| Conta inexistente | 404 |
