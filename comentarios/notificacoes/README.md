# Notificações

As notificações são criadas pela própria API quando alguém responde ou curte um comentário. O frontend só lê e marca como lidas.

## Fluxo

```
CommentService.CreateAsync (resposta)  ─┐
CommentLikeService.CreateAsync          ─┴─► NotificationService.NotifyAsync(userId, commentId, tipo)
                                               ├─ INotificationRepository.FindUnreadAsync
                                               ├─ existe → Quantity++ → UpdateAsync
                                               └─ não existe → CreateAsync (Quantity = 1)

GET   /api/Notifications/by-user/{userId}       (dono ou admin)  NotificationService.GetByUserIdAsync
PATCH /api/Notifications/{id}/read              (dono ou admin)  NotificationService.MarkAsReadAsync
PATCH /api/Notifications/by-user/{userId}/read  (dono ou admin)  NotificationService.MarkAllAsReadAsync
GET, POST, PUT, DELETE /api/Notifications...    (admin)          administração manual
```

## Dependências

`NotificationService` recebe `INotificationRepository`, `IUserRepository` e `ICommentRepository` (os dois últimos validam a criação manual pelo admin). `CommentService` e `CommentLikeService` recebem `INotificationService`.

## Tipos (`Domain/Entities/NotificationTypes.cs`)

```csharp
public const string Reply = "resposta";
public const string Like = "curtida";
```
Os valores gravados na coluna `tipo`. São os mesmos que a tela de perfil usa para montar o texto ("Respondeu ao seu comentário", "Curtiu seu comentário").

## Linha a linha

### `NotificationService.NotifyAsync`

```csharp
if (await repository.FindUnreadAsync(userId, commentId, type) is { } unread)
{
    unread.Quantity++;
    unread.UpdatedAt = DateTime.UtcNow;
    await repository.UpdateAsync(unread);
    return;
}
```
Se já há uma notificação não lida do mesmo tipo, para o mesmo comentário, soma 1 em vez de criar outra. Atualizar `UpdatedAt` a faz subir para o topo da lista.

```csharp
await repository.CreateAsync(new Notification
{
    Id = Guid.NewGuid(), UserId = userId, CommentId = commentId,
    Type = type, Quantity = 1, UpdatedAt = DateTime.UtcNow
});
```
Senão, cria uma nova, não lida. Depois de lida, o próximo evento abre outra notificação.

### `NotificationService.MarkAllAsReadAsync`

```csharp
actor.EnsureCanManage(userId);
```
Só o dono ou o admin; outro usuário recebe 403.

```csharp
return await repository.MarkAllAsReadAsync(userId, DateTime.UtcNow);
```
Devolve quantas mudaram. O controller responde `{ "updated": n }`.

### `NotificationRepository`

```csharp
public async Task<Notification?> FindUnreadAsync(Guid userId, Guid commentId, string type) =>
    await context.Notifications.FirstOrDefaultAsync(e =>
        e.UserId == userId && e.CommentId == commentId && e.Type == type && !e.IsRead);
```
Sem `AsNoTracking`, porque o resultado pode ser alterado e salvo logo em seguida.

```csharp
public Task<int> MarkAllAsReadAsync(Guid userId, DateTime readAt) =>
    context.Notifications
        .Where(e => e.UserId == userId && !e.IsRead)
        .ExecuteUpdateAsync(set => set.SetProperty(e => e.IsRead, true).SetProperty(e => e.UpdatedAt, readAt));
```
Um `UPDATE` só no banco. A versão do grupo lia todas as notificações e gravava uma por vez.

```csharp
.OrderByDescending(e => e.UpdatedAt)
```
Em `GetAllAsync` e `GetByUserIdAsync`: mais recentes primeiro.

Apagar um comentário apaga as notificações dele em cascata (chave estrangeira configurada no `AppDbContext`).

## Resultados

| Situação | Status |
|---|---|
| Listar as próprias notificações | 200, mais recentes primeiro |
| Marcar uma ou todas como lidas | 200 |
| Ler ou marcar notificações de outro usuário | 403 |
| Notificação inexistente | 404 |
| Criar, editar ou apagar sem ser admin | 403 |
