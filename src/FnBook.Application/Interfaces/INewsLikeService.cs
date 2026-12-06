using FnBook.Application.DTOs;
using FnBook.Application.Security;

namespace FnBook.Application.Interfaces;

public interface INewsLikeService
{
    Task<IEnumerable<NewsLikeResponseDto>> GetByNewsIdAsync(Guid newsId);
    Task<NewsLikeResponseDto?> CreateAsync(CreateNewsLikeDto dto, Actor actor);
    Task<bool> DeleteAsync(Guid userId, Guid newsId, Actor actor);
}
