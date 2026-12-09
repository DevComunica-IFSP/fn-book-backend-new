using FnBook.Application.DTOs;
using FnBook.Application.Interfaces;
using FnBook.Application.Mappings;
using FnBook.Application.Security;
using FnBook.Application.Validation;
using FnBook.Domain.Entities;
using FnBook.Domain.Interfaces;

namespace FnBook.Application.Services;

public class NotificationService(INotificationRepository repository, IUserRepository userRepository, ICommentRepository commentRepository) : INotificationService
{
    public async Task<IEnumerable<NotificationResponseDto>> GetAllAsync() =>
        (await repository.GetAllAsync()).Select(e => e.ToResponseDto());

    public async Task<NotificationResponseDto?> GetByIdAsync(Guid id, Actor actor)
    {
        var entity = await repository.GetByIdAsync(id);
        if (entity is null) return null;
        actor.EnsureCanManage(entity.UserId);
        return entity.ToResponseDto();
    }

    public async Task<IEnumerable<NotificationResponseDto>> GetByUserIdAsync(Guid userId, Actor actor)
    {
        actor.EnsureCanManage(userId);
        return (await repository.GetByUserIdAsync(userId)).Select(e => e.ToResponseDto());
    }

    public async Task<NotificationResponseDto> CreateAsync(CreateNotificationDto dto)
    {
        await ValidateAsync(dto);
        return (await repository.CreateAsync(dto.ToEntity())).ToResponseDto();
    }

    public async Task<NotificationResponseDto?> UpdateAsync(Guid id, UpdateNotificationDto dto)
    {
        var entity = await repository.GetByIdAsync(id);
        if (entity is null) return null;
        await ValidateAsync(dto);
        entity.ApplyUpdate(dto);
        return (await repository.UpdateAsync(entity)).ToResponseDto();
    }

    public Task<bool> DeleteAsync(Guid id) => repository.DeleteAsync(id);

    public async Task<NotificationResponseDto?> MarkAsReadAsync(Guid id, Actor actor)
    {
        var entity = await repository.GetByIdAsync(id);
        if (entity is null) return null;
        actor.EnsureCanManage(entity.UserId);
        entity.IsRead = true;
        entity.UpdatedAt = DateTime.UtcNow;
        return (await repository.UpdateAsync(entity)).ToResponseDto();
    }

    public async Task<int> MarkAllAsReadAsync(Guid userId, Actor actor)
    {
        actor.EnsureCanManage(userId);
        return await repository.MarkAllAsReadAsync(userId, DateTime.UtcNow);
    }

    public async Task NotifyAsync(Guid userId, Guid commentId, string type)
    {
        if (await repository.FindUnreadAsync(userId, commentId, type) is { } unread)
        {
            unread.Quantity++;
            unread.UpdatedAt = DateTime.UtcNow;
            await repository.UpdateAsync(unread);
            return;
        }

        await repository.CreateAsync(new Notification
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            CommentId = commentId,
            Type = type,
            Quantity = 1,
            UpdatedAt = DateTime.UtcNow
        });
    }

    private async Task ValidateAsync(CreateNotificationDto dto)
    {
        DtoValidator.Validate(dto);
        if (dto.UserId == Guid.Empty || await userRepository.GetByIdAsync(dto.UserId) is null)
            throw new ArgumentException("Usuário não encontrado.");
        if (dto.CommentId == Guid.Empty || await commentRepository.GetByIdAsync(dto.CommentId) is null)
            throw new ArgumentException("Comentário não encontrado.");
    }
}
