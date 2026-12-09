using FnBook.Domain.Entities;

namespace FnBook.Domain.Interfaces;

public interface INewsRepository
{
    Task<IEnumerable<News>> GetAllAsync();
    Task<News?> GetByIdAsync(Guid id);
    Task<News> CreateAsync(News news);
    Task<News> UpdateAsync(News news);
    Task<int?> RegisterViewAsync(Guid newsId, Guid userId);
    Task<int?> RegisterShareAsync(Guid newsId, Guid userId);
    Task<bool> DeleteAsync(Guid id);
}
