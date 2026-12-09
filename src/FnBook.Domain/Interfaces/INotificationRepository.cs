using FnBook.Domain.Entities;

namespace FnBook.Domain.Interfaces;

public interface INotificationRepository
{
    Task<IEnumerable<Notification>> GetAllAsync();
    Task<Notification?> GetByIdAsync(Guid id);
    Task<IEnumerable<Notification>> GetByUserIdAsync(Guid userId);
    Task<Notification?> FindUnreadAsync(Guid userId, Guid commentId, string type);
    Task<int> MarkAllAsReadAsync(Guid userId, DateTime readAt);
    Task<Notification> CreateAsync(Notification entity);
    Task<Notification> UpdateAsync(Notification entity);
    Task<bool> DeleteAsync(Guid id);
}
