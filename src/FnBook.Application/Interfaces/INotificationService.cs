using FnBook.Application.DTOs;
using FnBook.Application.Security;

namespace FnBook.Application.Interfaces;

public interface INotificationService
{
    Task<IEnumerable<NotificationResponseDto>> GetAllAsync();
    Task<NotificationResponseDto?> GetByIdAsync(Guid id, Actor actor);
    Task<IEnumerable<NotificationResponseDto>> GetByUserIdAsync(Guid userId, Actor actor);
    Task<NotificationResponseDto> CreateAsync(CreateNotificationDto dto);
    Task<NotificationResponseDto?> UpdateAsync(Guid id, UpdateNotificationDto dto);
    Task<bool> DeleteAsync(Guid id);
    Task<NotificationResponseDto?> MarkAsReadAsync(Guid id, Actor actor);
    Task<int> MarkAllAsReadAsync(Guid userId, Actor actor);
    Task NotifyAsync(Guid userId, Guid commentId, string type);
}
