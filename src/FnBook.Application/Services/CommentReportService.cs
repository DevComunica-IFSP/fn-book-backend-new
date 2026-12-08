using FnBook.Application.DTOs;
using FnBook.Application.Interfaces;
using FnBook.Application.Mappings;
using FnBook.Application.Security;
using FnBook.Application.Validation;
using FnBook.Domain.Interfaces;

namespace FnBook.Application.Services;

public class CommentReportService(ICommentReportRepository repository, ICommentRepository commentRepository, IUserRepository userRepository) : ICommentReportService
{
    public async Task<IEnumerable<CommentReportResponseDto>> GetAllAsync() =>
        (await repository.GetAllAsync()).Select(e => e.ToResponseDto());

    public async Task<CommentReportResponseDto?> GetByIdAsync(Guid id) =>
        (await repository.GetByIdAsync(id))?.ToResponseDto();

    public async Task<IEnumerable<CommentReportResponseDto>> GetByCommentIdAsync(Guid commentId) =>
        (await repository.GetByCommentIdAsync(commentId)).Select(e => e.ToResponseDto());

    public async Task<CommentReportResponseDto> CreateAsync(CreateCommentReportDto dto, Actor actor)
    {
        DtoValidator.Validate(dto);
        if (dto.CommentId == Guid.Empty || await commentRepository.GetByIdAsync(dto.CommentId) is null)
            throw new ArgumentException("Comentário não encontrado.");
        if (await userRepository.GetByIdAsync(actor.UserId) is null)
            throw new ArgumentException("Usuário não encontrado.");

        return (await repository.CreateAsync(dto.ToEntity(actor.UserId))).ToResponseDto();
    }

    public async Task<CommentReportResponseDto?> UpdateAsync(Guid id, UpdateCommentReportDto dto)
    {
        var entity = await repository.GetByIdAsync(id);
        if (entity is null) return null;
        DtoValidator.Validate(dto);
        entity.ApplyUpdate(dto);
        return (await repository.UpdateAsync(entity)).ToResponseDto();
    }

    public Task<bool> DeleteAsync(Guid id) => repository.DeleteAsync(id);
}
