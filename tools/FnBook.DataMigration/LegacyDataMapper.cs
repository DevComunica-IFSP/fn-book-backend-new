using System.Security.Cryptography;
using System.Text;
using FnBook.Domain.Entities;

namespace FnBook.DataMigration;

internal sealed record MappedData(
    IReadOnlyList<Uf> Ufs,
    IReadOnlyList<Category> Categories,
    IReadOnlyList<User> Users,
    IReadOnlyList<News> News,
    IReadOnlyList<NewsOrigin> Origins,
    IReadOnlyList<Comment> Comments,
    IReadOnlyList<CommentLike> CommentLikes,
    IReadOnlyList<NewsLike> NewsLikes,
    IReadOnlyList<CommentReport> CommentReports,
    IReadOnlyList<Notification> Notifications,
    IReadOnlyList<ConsultedSource> ConsultedSources,
    IReadOnlyList<SimilarNews> SimilarNews);

internal static class LegacyDataMapper
{
    public static MappedData Map(LegacyData source)
    {
        var ufIds = BuildMap(source.Ufs.Select(item => item.Id), "Uf");
        var categoryIds = BuildMap(source.Categories.Select(item => item.Id), "Categoria");
        var userIds = BuildMap(source.Users.Select(item => item.Id), "Usuario");
        var newsIds = BuildMap(source.News.Select(item => item.Id), "Noticia");
        var originIds = BuildMap(source.Origins.Select(item => item.Id), "Origem");
        var commentIds = BuildMap(source.Comments.Select(item => item.Id), "Comentario");
        var reportIds = BuildMap(source.CommentReports.Select(item => item.Id), "Denuncia_Comentario");
        var notificationIds = BuildMap(source.Notifications.Select(item => item.Id), "Notificacao");
        var sourceIds = BuildMap(source.ConsultedSources.Select(item => item.Id), "Fonte_Consultada");

        return new MappedData(
            source.Ufs.Select(item => new Uf
            {
                UfId = ufIds[item.Id],
                Sigla = item.Sigla,
                Nome = item.Nome
            }).ToList(),

            source.Categories.Select(item => new Category
            {
                Id = categoryIds[item.Id],
                Name = item.Name
            }).ToList(),

            source.Users.Select(item => new User
            {
                Id = userIds[item.Id],
                Name = item.Name,
                Email = item.Email,
                PasswordHash = item.PasswordHash,
                ProfilePicture = item.ProfilePicture,
                StateId = Optional(ufIds, item.UfId, "Uf", "Usuario"),
                UserType = item.UserType,
                ContributorScore = item.ContributorScore,
                // A tabela legada não possui coluna "ativo"; todos os usuários importados ficam ativos.
                IsActive = true,
                CreatedAt = AsUtc(item.CreatedAt),
                UpdatedAt = null
            }).ToList(),

            source.News.Select(item => new News
            {
                Id = newsIds[item.Id],
                Title = item.Title,
                Text = item.Text,
                Image = item.Image,
                CategoryId = Optional(categoryIds, item.CategoryId, "Categoria", "Noticia"),
                ContentHash = item.ContentHash,
                CreatedBy = Optional(userIds, item.CreatedBy, "Usuario", "Noticia"),
                Views = item.Views,
                AiTruth = item.AiTruth,
                Justification = item.Justification,
                AiModel = item.AiModel,
                AiConfidence = item.AiConfidence,
                AiClassificationDate = AsUtc(item.AiClassificationDate),
                FinalTruth = item.FinalTruth,
                IsVerified = item.IsVerified,
                VerifiedBy = Optional(userIds, item.VerifiedBy, "Usuario", "Noticia"),
                VerificationDate = AsUtc(item.VerificationDate),
                Embedding = item.Embedding
            }).ToList(),

            source.Origins.Select(item => new NewsOrigin
            {
                OrigemId = originIds[item.Id],
                UserId = Required(userIds, item.UserId, "Usuario", "Origem"),
                NewsId = Required(newsIds, item.NewsId, "Noticia", "Origem"),
                UfId = Required(ufIds, item.UfId, "Uf", "Origem"),
                Date = AsUtc(item.Date)
            }).ToList(),

            source.Comments.Select(item => new Comment
            {
                Id = commentIds[item.Id],
                UserId = Required(userIds, item.UserId, "Usuario", "Comentario"),
                NewsId = Required(newsIds, item.NewsId, "Noticia", "Comentario"),
                ParentCommentId = Optional(commentIds, item.ParentCommentId, "Comentario", "Comentario"),
                Text = item.Text,
                Date = AsUtc(item.Date)
            }).ToList(),

            source.CommentLikes.Select(item => new CommentLike
            {
                UserId = Required(userIds, item.UserId, "Usuario", "Curtida_Comentario"),
                CommentId = Required(commentIds, item.CommentId, "Comentario", "Curtida_Comentario")
            }).ToList(),

            source.NewsLikes.Select(item => new NewsLike
            {
                UserId = Required(userIds, item.UserId, "Usuario", "Curtida_Noticia"),
                NewsId = Required(newsIds, item.NewsId, "Noticia", "Curtida_Noticia")
            }).ToList(),

            source.CommentReports.Select(item => new CommentReport
            {
                Id = reportIds[item.Id],
                CommentId = Required(commentIds, item.CommentId, "Comentario", "Denuncia_Comentario"),
                UserId = Required(userIds, item.UserId, "Usuario", "Denuncia_Comentario"),
                Reason = item.Reason,
                Date = AsUtc(item.Date)
            }).ToList(),

            source.Notifications.Select(item => new Notification
            {
                Id = notificationIds[item.Id],
                UserId = Required(userIds, item.UserId, "Usuario", "Notificacao"),
                CommentId = Required(commentIds, item.CommentId, "Comentario", "Notificacao"),
                Type = item.Type,
                Quantity = item.Quantity,
                IsRead = item.IsRead,
                UpdatedAt = AsUtc(item.UpdatedAt)
            }).ToList(),

            source.ConsultedSources.Select(item => new ConsultedSource
            {
                Id = sourceIds[item.Id],
                NewsId = Required(newsIds, item.NewsId, "Noticia", "Fonte_Consultada"),
                Url = item.Url,
                Summary = item.Summary
            }).ToList(),

            source.SimilarNews.Select(item => new SimilarNews
            {
                NewsId = Required(newsIds, item.NewsId, "Noticia", "Noticia_Similar"),
                SimilarNewsId = Required(newsIds, item.SimilarNewsId, "Noticia", "Noticia_Similar"),
                Similarity = item.Similarity,
                Date = AsUtc(item.Date)
            }).ToList());
    }

    private static Dictionary<long, Guid> BuildMap(IEnumerable<long> ids, string table)
    {
        var map = new Dictionary<long, Guid>();

        foreach (var id in ids)
        {
            if (!map.TryAdd(id, CreateDeterministicId(table, id)))
            {
                throw new InvalidOperationException($"ID duplicado em {table}: {id}.");
            }
        }

        return map;
    }

    private static Guid CreateDeterministicId(string table, long id)
    {
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes($"{table}:{id}"));
        return new Guid(hash.AsSpan(0, 16));
    }

    private static Guid Required(
        IReadOnlyDictionary<long, Guid> map,
        long id,
        string targetTable,
        string sourceTable)
    {
        if (!map.TryGetValue(id, out var value))
        {
            throw new InvalidOperationException(
                $"Referência inválida em {sourceTable}: registro {targetTable} com id {id} não existe.");
        }

        return value;
    }

    private static Guid? Optional(
        IReadOnlyDictionary<long, Guid> map,
        long? id,
        string targetTable,
        string sourceTable)
        => id is null ? null : Required(map, id.Value, targetTable, sourceTable);

    private static DateTime AsUtc(DateTime value)
        => value.Kind == DateTimeKind.Utc ? value : DateTime.SpecifyKind(value, DateTimeKind.Utc);

    private static DateTime? AsUtc(DateTime? value)
        => value is null ? null : AsUtc(value.Value);
}
