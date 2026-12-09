using FnBook.Application.DTOs;
using FnBook.Application.Security;

namespace FnBook.Application.Interfaces;

public interface INewsService
{
    Task<IEnumerable<NewsResponseDto>> GetAllAsync();
    Task<NewsResponseDto?> GetByIdAsync(Guid id);
    Task<NewsResponseDto> CreateAsync(CreateNewsDto dto, Actor actor);
    Task<NewsResponseDto?> UpdateAsync(Guid id, UpdateNewsDto dto, Actor actor);
    Task<NewsResponseDto?> VerifyAsync(Guid id, VerifyNewsDto dto, Actor actor);
    Task<int?> RegisterViewAsync(Guid id, Actor actor);
    Task<int?> RegisterShareAsync(Guid id, Actor actor);
    Task<bool> DeleteAsync(Guid id, Actor actor);
}
