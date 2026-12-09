using FnBook.Application.DTOs;

namespace FnBook.Application.Interfaces;

public interface ILikeCountService
{
    Task<LikeCountsDto> GetAsync(IReadOnlyList<Guid> newsIds, IReadOnlyList<Guid> commentIds);
}
