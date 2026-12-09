# Comentários e curtidas

## Fluxo

```
POST /api/Comments  { newsId, text, parentCommentId? }   (logado)
└─ CommentService.CreateAsync
   ├─ INewsRepository.GetByIdAsync(newsId)              não existe → 400
   ├─ ICommentRepository.GetByIdAsync(parentCommentId)  não existe ou é de outra notícia → 400
   ├─ ICommentRepository.CreateAsync
   ├─ INotificationService.NotifyAsync(autor do pai, pai, "resposta")   se quem responde não é o autor
   └─ IUserRepository.GetByIdAsync(autor)                preenche "author" na resposta

GET /api/Comments   (anônimo)
└─ CommentService.GetAllAsync
   ├─ ICommentRepository.GetAllAsync
   └─ IUserRepository.GetByIdsAsync(autores)            uma consulta para todos os autores

POST /api/comment-likes  { commentId }   (logado)
└─ CommentLikeService.CreateAsync
   ├─ ICommentRepository.GetByIdAsync(commentId)        não existe → 400
   ├─ ICommentLikeRepository.ExistsAsync                já curtiu → 409
   ├─ ICommentLikeRepository.CreateAsync
   └─ INotificationService.NotifyAsync(autor, comentário, "curtida")    se quem curte não é o autor

POST /api/news-likes  { newsId }   (logado)
└─ NewsLikeService.CreateAsync
   ├─ INewsRepository.GetByIdAsync(newsId)              não existe → 400
   ├─ INewsLikeRepository.ExistsAsync                   já curtiu → 409
   └─ INewsLikeRepository.CreateAsync

GET /api/like-counts?newsIds=...&commentIds=...   (anônimo)
└─ LikeCountService.GetAsync
   ├─ INewsLikeRepository.CountByNewsIdsAsync
   └─ ICommentLikeRepository.CountByCommentIdsAsync
```

## Dependências

| Classe | Recebe |
|---|---|
| `CommentService` | `ICommentRepository`, `INewsRepository`, `INotificationService`, `IUserRepository` |
| `CommentLikeService` | `ICommentLikeRepository`, `ICommentRepository`, `INotificationService` |
| `NewsLikeService` | `INewsLikeRepository`, `INewsRepository` |
| `LikeCountService` | `INewsLikeRepository`, `ICommentLikeRepository` |

Todas são scoped, em `DependencyInjection.AddInfrastructure`. `NotificationService` não depende de nenhum desses serviços, então não há ciclo.

## Linha a linha

### `CommentService.CreateAsync`

```csharp
if (await _newsRepository.GetByIdAsync(dto.NewsId) is null)
    throw new ArgumentException("Notícia não encontrada.");
```
Antes, comentar numa notícia inexistente estourava a chave estrangeira do banco e dava 500. Agora dá 400 com mensagem.

```csharp
var parent = dto.ParentCommentId is { } parentId ? await _commentRepository.GetByIdAsync(parentId) : null;
```
Se é resposta, carrega o comentário respondido.

```csharp
if (dto.ParentCommentId is not null && parent?.NewsId != dto.NewsId)
    throw new ArgumentException("O comentário respondido não existe nesta notícia.");
```
Recusa resposta a comentário que não existe ou que está em outra notícia. Sem isso, a árvore de respostas de uma notícia podia apontar para outra.

```csharp
var created = await _commentRepository.CreateAsync(dto.ToEntity(actor.UserId));
```
O autor vem do token.

```csharp
if (parent is not null && parent.UserId != actor.UserId)
    await _notificationService.NotifyAsync(parent.UserId, parent.Id, NotificationTypes.Reply);
```
Avisa o autor do comentário respondido, a menos que ele esteja respondendo a si mesmo. A notificação aponta para o comentário dele (`parent.Id`), não para a resposta: assim várias respostas ao mesmo comentário somam numa notificação só ("3 pessoas — Responderam ao seu comentário").

`[Required]` no `Text` já recusa texto vazio ou só com espaços, antes do serviço.

```csharp
return await ToResponseDtoAsync(created);
```
Devolve o comentário com `author` (id, nome e foto de quem comentou). O site mostra nome e foto sem chamar `/api/Users`, que exige login.

### `CommentService.GetAllAsync`

```csharp
var comments = (await _commentRepository.GetAllAsync()).ToList();
var authors = (await _userRepository.GetByIdsAsync(comments.Select(c => c.UserId))).ToDictionary(u => u.Id);
return comments.Select(c => c.ToResponseDto(authors.GetValueOrDefault(c.UserId)));
```
Busca todos os autores de uma vez (`WHERE usuario_id IN (...)`), em vez de uma consulta por comentário. `GetValueOrDefault` deixa `author` como `null` se a conta foi apagada.

### `CommentLikeService.CreateAsync`

```csharp
var comment = await _commentRepository.GetByIdAsync(dto.CommentId)
    ?? throw new ArgumentException("Comentário não encontrado.");
```
Precisa do comentário para saber o autor. Inexistente: 400 em vez de 500.

```csharp
if (await _commentLikeRepository.ExistsAsync(actor.UserId, dto.CommentId))
    return null;
```
Já curtiu: o controller devolve 409. O frontend usa o 409 para alternar (descurtir).

```csharp
var created = await _commentLikeRepository.CreateAsync(dto.ToEntity(actor.UserId));
if (comment.UserId != actor.UserId)
    await _notificationService.NotifyAsync(comment.UserId, comment.Id, NotificationTypes.Like);
```
Grava a curtida e avisa o autor, exceto quando ele curte o próprio comentário. Descurtir não desfaz a notificação.

### `NewsLikeService.CreateAsync`

Mesma ideia, sem notificação: a tabela de notificações exige um comentário, então curtida em notícia não gera aviso.

### Rotas de listagem

```csharp
[HttpGet("by-news/{newsId:guid}")]
[HttpGet("noticia/{newsId:guid}")]
```
`by-news` e `by-comment` seguem o padrão do resto da API (`/api/NewsOrigins/by-news`, `/api/Notifications/by-user`). `noticia` e `comentario` são os nomes antigos, que o `api.js` atual ainda usa. É a mesma ação com dois caminhos, então nada se repete no código.

### `LikeCountService.GetAsync`

```csharp
public const int MaxIds = 150;
```
O Kestrel aceita linhas de requisição de até 8 KB. Cada ID na query ocupa uns 45 caracteres, então cerca de 180 IDs já estouram e o servidor responde 414 antes da API. Com 150, quem passa do limite recebe 400 com mensagem.

```csharp
if (newsIds.Count + commentIds.Count > MaxIds)
    throw new ArgumentException($"Envie no máximo {MaxIds} IDs por consulta.");
```
Conta as duas listas juntas, porque elas dividem a mesma URL.

```csharp
var news = newsIds.Count == 0 ? [] : await newsLikes.CountByNewsIdsAsync(newsIds.Distinct().ToArray());
var comments = commentIds.Count == 0 ? [] : await commentLikes.CountByCommentIdsAsync(commentIds.Distinct().ToArray());
```
Uma consulta por lista, só se ela tiver IDs.

```csharp
NewsCounts = newsIds.Select(id => news.GetValueOrDefault(id)).ToArray(),
CommentCounts = commentIds.Select(id => comments.GetValueOrDefault(id)).ToArray()
```
Devolve na mesma ordem e no mesmo tamanho da lista enviada, com 0 para quem não tem curtida. O `api.js` confere exatamente isso.

### Repositórios

```csharp
await _context.NewsLikes.AsNoTracking()
    .Where(nl => newsIds.Contains(nl.NewsId))
    .GroupBy(nl => nl.NewsId)
    .ToDictionaryAsync(g => g.Key, g => g.Count());
```
Vira `SELECT noticia_id, COUNT(*) ... WHERE noticia_id IN (...) GROUP BY noticia_id`: um `SELECT` só, em vez de um por item. `CountByCommentIdsAsync` é igual para comentários.

## Resultados

| Situação | Status |
|---|---|
| Comentário ou curtida criados | 201 |
| Notícia, comentário ou comentário pai inexistente; pai de outra notícia; texto vazio | 400 `{ error }` |
| Curtida repetida | 409 `{ error }` |
| Descurtir a curtida de outra pessoa | 403 |
| `like-counts` com mais de 150 IDs | 400 `{ error }` |
| `like-counts` | 200 `{ newsCounts: [...], commentCounts: [...] }` |

A página inicial pede a contagem de todas as notícias de uma vez. Com mais de 150 notícias, a chamada recebe 400. Para passar disso, o frontend precisa paginar as notícias ou pedir a contagem em partes.
