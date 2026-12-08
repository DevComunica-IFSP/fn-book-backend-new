namespace FnBook.Application.Security;

public sealed record Actor(Guid UserId, bool IsAdmin)
{
    public bool IsOwnerOf(Guid? ownerId) => ownerId.HasValue && ownerId.Value == UserId;

    public bool CanManage(Guid? ownerId) => IsAdmin || IsOwnerOf(ownerId);

    public void EnsureCanManage(Guid? ownerId)
    {
        if (!CanManage(ownerId))
            throw new ForbiddenAccessException();
    }

    public void EnsureIsOwner(Guid? ownerId)
    {
        if (!IsOwnerOf(ownerId))
            throw new ForbiddenAccessException();
    }
}
