# Notícias

Qualquer usuário logado publica. O admin verifica, e o selo de verificado só existe por essa rota.

## Fluxo

```
GET    /api/News                   (anônimo)       NewsService.GetAllAsync
GET    /api/News/{id}              (anônimo)       NewsService.GetByIdAsync
POST   /api/News                   (logado)        NewsService.CreateAsync
PUT    /api/News/{id}              (dono ou admin) NewsService.UpdateAsync
PUT    /api/News/{id}/verification (admin)         NewsService.VerifyAsync
DELETE /api/News/{id}              (dono ou admin) NewsService.DeleteAsync
POST   /api/News/{id}/views        (logado)        NewsService.RegisterViewAsync  → NewsRepository.RegisterViewAsync
POST   /api/News/{id}/shares       (logado)        NewsService.RegisterShareAsync → NewsRepository.RegisterShareAsync
```

## Dependências

`NewsController` recebe `INewsService`. `NewsService` recebe `INewsRepository`. `NewsRepository` recebe `AppDbContext`. Todos são scoped e ficam em `DependencyInjection.AddInfrastructure`.

## Limite do título

A coluna `titulo` é `HasMaxLength(255)`. O frontend deixava digitar 500 caracteres: no SQLite passava, no SQL Server (Azure) dava erro 500.

```csharp
public static class NewsRules { public const int TitleMaxLength = 255; }
```
Um lugar só para o número.

```csharp
[Required(ErrorMessage = "O título é obrigatório.")]
[StringLength(NewsRules.TitleMaxLength, ErrorMessage = "O título deve ter até 255 caracteres.")]
public string Title { get; init; } = string.Empty;

[Required(ErrorMessage = "O texto é obrigatório.")]
public string Text { get; init; } = string.Empty;
```
Vale em `CreateNewsDto` e `UpdateNewsDto`. `[Required]` também recusa texto só com espaços.

```csharp
DtoValidator.Validate(dto);
```
Primeira linha de `CreateAsync` e `UpdateAsync`, para a regra valer fora do HTTP também.

## Linha a linha

### `NewsService.CreateAsync`

```csharp
DtoValidator.Validate(dto);
var created = await _newsRepository.CreateAsync(dto.ToEntity(actor.UserId));
return created.ToResponseDto();
```
O autor (`createdBy`) vem do token, nunca do corpo. `ToEntity` começa com `IsVerified = false`, `views` e `shares` em 0.

### `NewsService.UpdateAsync`

```csharp
DtoValidator.Validate(dto);
var news = await _newsRepository.GetByIdAsync(id);
if (news is null) return null;
```
Não existe: o controller devolve 404.

```csharp
actor.EnsureCanManage(news.CreatedBy);
```
Só o autor ou o admin. Notícia sem autor (dados antigos) só o admin altera.

```csharp
if (news.Title != dto.Title || news.Text != dto.Text)
    news.ClearVerification();
```
O veredito vale para o conteúdo que o admin leu. Se o título ou o texto mudam, o selo cai e a notícia volta a "aguardando verificação".

```csharp
news.ApplyUpdate(dto);
var updated = await _newsRepository.UpdateAsync(news);
return updated.ToResponseDto();
```
`ApplyUpdate` não toca em `finalTruth`, `isVerified`, `verifiedBy`, `verificationDate`, `views` nem `shares`.

### `NewsService.VerifyAsync`

```csharp
if (!actor.IsAdmin) throw new ForbiddenAccessException();
```
Segunda barreira; a rota já tem `[Authorize(Roles = Roles.Admin)]`.

```csharp
DtoValidator.Validate(dto);
```
`finalTruth` é obrigatório (`true` ou `false`).

```csharp
news.Verify(dto.FinalTruth!.Value, actor.UserId, DateTime.UtcNow);
```
Grava o veredito, quem verificou e quando. O servidor define o admin e a data; o corpo não consegue forjar.

### Visualizações e compartilhamentos

Exigem login, como as outras ações de escrita. Cada usuário conta **uma única vez por notícia**, para sempre. Quem já contou fica gravado no banco, na tabela `Interacao_Noticia`, então reiniciar a API não muda nada.

#### Tabela `Interacao_Noticia`

| Coluna | Tipo | Significado |
|---|---|---|
| `usuario_id` | GUID | quem viu ou compartilhou |
| `noticia_id` | GUID | a notícia |
| `tipo` | texto até 20 | `visualizacao` ou `compartilhamento` (`NewsInteractionTypes`) |
| `data` | data e hora UTC | quando contou |

A chave primária é `(usuario_id, noticia_id, tipo)`: o próprio banco impede a mesma pessoa de contar duas vezes o mesmo tipo na mesma notícia. Uma tabela com `tipo` serve aos dois contadores, em vez de duas tabelas iguais. Como `Curtida_Noticia`, não tem chave estrangeira; apagar a notícia deixa as linhas dela sem uso, mas elas não aparecem em lugar nenhum.

As colunas `visualizacoes` e `compartilhamentos` de `Noticia` continuam guardando o total. Assim a listagem de notícias não precisa contar linhas, e as visualizações que já existiam nos dados antigos se mantêm.

#### Código

`NewsController`:
```csharp
[HttpPost("{id:guid}/views")]
public async Task<IActionResult> RegisterView(Guid id) =>
    await _newsService.RegisterViewAsync(id, User.ToActor()) is { } views ? Ok(views) : NotFound();
```
Sem `[AllowAnonymous]`, vale o `[Authorize]` do controller: sem token, 401. `User.ToActor()` tira o usuário do token, como nas outras rotas. 200 com o total, ou 404. `shares` é igual.

`NewsService`:
```csharp
public Task<int?> RegisterViewAsync(Guid id, Actor actor) => _newsRepository.RegisterViewAsync(id, actor.UserId);
```
Só repassa a notícia e o usuário do token.

`NewsRepository`:
```csharp
public Task<int?> RegisterViewAsync(Guid newsId, Guid userId) =>
    RegisterOnceAsync(newsId, userId, NewsInteractionTypes.View, n => n.Views);
public Task<int?> RegisterShareAsync(Guid newsId, Guid userId) =>
    RegisterOnceAsync(newsId, userId, NewsInteractionTypes.Share, n => n.Shares);
```
Os dois usam o mesmo código; muda o tipo gravado e a coluna somada. `n => n.Views` é uma expressão: o EF a traduz para o nome da coluna no SQL.

```csharp
var news = _context.News.Where(n => n.Id == newsId);
if (!await news.AnyAsync())
    return null;
```
Notícia inexistente: `null`, que o controller transforma em 404.

```csharp
if (await TryAddInteractionAsync(new NewsInteraction { UserId = userId, NewsId = newsId, Type = type, Date = DateTime.UtcNow }))
```
Tenta gravar "este usuário viu esta notícia". Só soma se a gravação for nova.

```csharp
var incremented = Expression.Lambda<Func<News, int>>(
    Expression.Add(counter.Body, Expression.Constant(1)), counter.Parameters);
await news.ExecuteUpdateAsync(set => set.SetProperty(counter, incremented));
```
Monta `n => n.Views + 1` e executa `UPDATE Noticia SET visualizacoes = visualizacoes + 1 WHERE noticia_id = @id`. A soma é feita pelo banco, então duas pessoas diferentes ao mesmo tempo não se perdem.

```csharp
return await news.Select(counter).SingleAsync();
```
Lê o total direto do banco e devolve, contando ou não.

`TryAddInteractionAsync`:
```csharp
if (await _context.NewsInteractions.AnyAsync(i =>
        i.UserId == interaction.UserId && i.NewsId == interaction.NewsId && i.Type == interaction.Type))
    return false;
```
Já existe: não soma. Esse é o caso normal de quem abre a mesma notícia de novo.

```csharp
_context.NewsInteractions.Add(interaction);
try
{
    await _context.SaveChangesAsync();
    return true;
}
catch (DbUpdateException)
{
    _context.Entry(interaction).State = EntityState.Detached;
    return false;
}
```
Grava. Se duas abas do mesmo usuário chegarem juntas, as duas passam pelo `AnyAsync`, mas a chave primária deixa só uma gravar; a outra recebe `DbUpdateException` e é tratada como "já contou", em vez de virar 500. `Detached` tira a linha recusada do EF, para ela não ser tentada de novo.

Não há transação aberta à mão entre o `INSERT` e o `UPDATE`. No Azure o EF repete comandos que falham (`EnableRetryOnFailure`), e esse modo recusa transações abertas manualmente. Se a API cair exatamente entre os dois comandos, aquela visualização fica gravada sem somar; é um risco pequeno e só afeta o número.

A migration `AddBirthDateSharesAndNewsInteractions` cria a coluna `compartilhamentos` (`int`, padrão 0) e a tabela `Interacao_Noticia`. `NewsResponseDto` ganhou `shares`.

## Resultados

| Situação | Status |
|---|---|
| Criada | 201 |
| Título vazio ou com mais de 255, texto vazio | 400 `{ error }` |
| Editar ou apagar notícia de outro, sem ser admin | 403 |
| Verificar sem ser admin | 403 |
| `views` e `shares` sem login | 401 |
| Notícia inexistente (inclusive em `views` e `shares`) | 404 |
| `views` e `shares` | 200 com o total atual (número); o mesmo usuário nunca soma duas vezes |
