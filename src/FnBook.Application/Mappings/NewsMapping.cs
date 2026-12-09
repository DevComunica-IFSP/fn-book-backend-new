using FnBook.Application.DTOs;
using FnBook.Domain.Entities;

namespace FnBook.Application.Mappings;

public static class NewsMapping
{
    public static NewsResponseDto ToResponseDto(this News news) => new()
    {
        Id = news.Id,
        Title = news.Title,
        Text = news.Text,
        Image = news.Image,
        CategoryId = news.CategoryId,
        ContentHash = news.ContentHash,
        CreatedBy = news.CreatedBy,
        Views = news.Views,
        Shares = news.Shares,
        AiTruth = news.AiTruth,
        Justification = news.Justification,
        AiModel = news.AiModel,
        AiConfidence = news.AiConfidence,
        AiClassificationDate = news.AiClassificationDate,
        FinalTruth = news.FinalTruth,
        IsVerified = news.IsVerified,
        VerifiedBy = news.VerifiedBy,
        VerificationDate = news.VerificationDate,
        Embedding = news.Embedding
    };

    public static News ToEntity(this CreateNewsDto dto, Guid authorId) => new()
    {
        Id = Guid.NewGuid(),
        Title = dto.Title,
        Text = dto.Text,
        Image = dto.Image,
        CategoryId = dto.CategoryId,
        ContentHash = dto.ContentHash,
        CreatedBy = authorId,
        AiTruth = dto.AiTruth,
        Justification = dto.Justification,
        AiModel = dto.AiModel,
        AiConfidence = dto.AiConfidence,
        AiClassificationDate = dto.AiClassificationDate,
        IsVerified = false,
        Embedding = dto.Embedding
    };

    public static void Verify(this News news, bool finalTruth, Guid adminId, DateTime date)
    {
        news.FinalTruth = finalTruth;
        news.IsVerified = true;
        news.VerifiedBy = adminId;
        news.VerificationDate = date;
    }

    public static void ClearVerification(this News news)
    {
        news.FinalTruth = null;
        news.IsVerified = false;
        news.VerifiedBy = null;
        news.VerificationDate = null;
    }

    public static void ApplyUpdate(this News news, UpdateNewsDto dto)
    {
        news.Title = dto.Title;
        news.Text = dto.Text;
        news.Image = dto.Image;
        news.CategoryId = dto.CategoryId;
        news.ContentHash = dto.ContentHash;
        news.AiTruth = dto.AiTruth;
        news.Justification = dto.Justification;
        news.AiModel = dto.AiModel;
        news.AiConfidence = dto.AiConfidence;
        news.AiClassificationDate = dto.AiClassificationDate;
        news.Embedding = dto.Embedding;
    }
}
