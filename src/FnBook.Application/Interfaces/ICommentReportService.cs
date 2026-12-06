using FnBook.Application.DTOs;
using FnBook.Application.Security;

namespace FnBook.Application.Interfaces;

public interface ICommentReportService
{
    Task<IEnumerable<CommentReportResponseDto>> GetAllAsync();
    Task<CommentReportResponseDto?> GetByIdAsync(Guid id);
    Task<IEnumerable<CommentReportResponseDto>> GetByCommentIdAsync(Guid commentId);
    Task<CommentReportResponseDto> CreateAsync(CreateCommentReportDto dto, Actor actor);
    Task<CommentReportResponseDto?> UpdateAsync(Guid id, UpdateCommentReportDto dto);
    Task<bool> DeleteAsync(Guid id);
}
