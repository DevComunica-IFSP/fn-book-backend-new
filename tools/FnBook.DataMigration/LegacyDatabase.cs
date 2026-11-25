using System.Globalization;
using Microsoft.Data.Sqlite;

namespace FnBook.DataMigration;

internal sealed record LegacyUf(long Id, string Sigla, string Nome);

internal sealed record LegacyCategory(long Id, string Name);

internal sealed record LegacyUser(
    long Id,
    string Email,
    string PasswordHash,
    string Name,
    string? ProfilePicture,
    long? UfId,
    string UserType,
    int ContributorScore,
    DateTime CreatedAt);

internal sealed record LegacyNews(
    long Id,
    string Title,
    string Text,
    string? Image,
    long? CategoryId,
    string? ContentHash,
    long? CreatedBy,
    int Views,
    bool? AiTruth,
    string? Justification,
    string? AiModel,
    decimal? AiConfidence,
    DateTime? AiClassificationDate,
    bool? FinalTruth,
    bool IsVerified,
    long? VerifiedBy,
    DateTime? VerificationDate,
    string? Embedding);

internal sealed record LegacyOrigin(long Id, long NewsId, long UserId, long UfId, DateTime Date);

internal sealed record LegacyComment(
    long Id,
    long UserId,
    long NewsId,
    long? ParentCommentId,
    string Text,
    DateTime Date,
    string Status);

internal sealed record LegacyCommentLike(long UserId, long CommentId);

internal sealed record LegacyNewsLike(long UserId, long NewsId);

internal sealed record LegacyCommentReport(long Id, long CommentId, long UserId, string Reason, DateTime Date);

internal sealed record LegacyNotification(
    long Id,
    long UserId,
    long CommentId,
    string Type,
    int Quantity,
    bool IsRead,
    DateTime UpdatedAt);

internal sealed record LegacyConsultedSource(long Id, long NewsId, string Url, string Summary);

internal sealed record LegacySimilarNews(long NewsId, long SimilarNewsId, decimal Similarity, DateTime Date);

internal sealed record LegacyData(
    IReadOnlyList<LegacyUf> Ufs,
    IReadOnlyList<LegacyCategory> Categories,
    IReadOnlyList<LegacyUser> Users,
    IReadOnlyList<LegacyNews> News,
    IReadOnlyList<LegacyOrigin> Origins,
    IReadOnlyList<LegacyComment> Comments,
    IReadOnlyList<LegacyCommentLike> CommentLikes,
    IReadOnlyList<LegacyNewsLike> NewsLikes,
    IReadOnlyList<LegacyCommentReport> CommentReports,
    IReadOnlyList<LegacyNotification> Notifications,
    IReadOnlyList<LegacyConsultedSource> ConsultedSources,
    IReadOnlyList<LegacySimilarNews> SimilarNews)
{
    public static LegacyData Read(string path)
    {
        if (!File.Exists(path))
        {
            throw new FileNotFoundException($"Banco SQLite de origem não encontrado: {path}", path);
        }

        using var connection = new SqliteConnection(
            new SqliteConnectionStringBuilder
            {
                DataSource = path,
                Mode = SqliteOpenMode.ReadOnly
            }.ToString());

        connection.Open();

        return new LegacyData(
            Query(connection,
                """SELECT uf_id, sigla, nome FROM "Uf";""",
                reader => new LegacyUf(
                    reader.Int64("uf_id"),
                    reader.Text("sigla"),
                    reader.Text("nome"))),

            Query(connection,
                """SELECT categoria_id, nome FROM "Categoria";""",
                reader => new LegacyCategory(
                    reader.Int64("categoria_id"),
                    reader.Text("nome"))),

            Query(connection,
                """SELECT usuario_id, email, senha, nome_completo, foto_perfil, uf_id, tipo_usuario, score_contribuidor, data_cadastro FROM "Usuario";""",
                reader => new LegacyUser(
                    reader.Int64("usuario_id"),
                    reader.Text("email"),
                    reader.Text("senha"),
                    reader.Text("nome_completo"),
                    reader.NullableText("foto_perfil"),
                    reader.NullableInt64("uf_id"),
                    reader.Text("tipo_usuario"),
                    reader.Int32("score_contribuidor"),
                    reader.DateTimeValue("data_cadastro"))),

            Query(connection,
                """
                SELECT noticia_id, titulo, texto, imagem, categoria_id, hash_conteudo, cadastrado_por,
                       visualizacoes, verdadeiro_ia, justificativa, modelo_ia, confianca_ia,
                       data_classificacao_ia, verdadeiro_final, verificado, verificado_por,
                       data_verificacao, embedding
                FROM "Noticia";
                """,
                reader => new LegacyNews(
                    reader.Int64("noticia_id"),
                    reader.Text("titulo"),
                    reader.Text("texto"),
                    reader.NullableText("imagem"),
                    reader.NullableInt64("categoria_id"),
                    reader.NullableText("hash_conteudo"),
                    reader.NullableInt64("cadastrado_por"),
                    reader.Int32("visualizacoes"),
                    reader.NullableBoolean("verdadeiro_ia"),
                    reader.NullableText("justificativa"),
                    reader.NullableText("modelo_ia"),
                    reader.NullableDecimal("confianca_ia"),
                    reader.NullableDateTimeValue("data_classificacao_ia"),
                    reader.NullableBoolean("verdadeiro_final"),
                    reader.Boolean("verificado"),
                    reader.NullableInt64("verificado_por"),
                    reader.NullableDateTimeValue("data_verificacao"),
                    reader.NullableText("embedding"))),

            Query(connection,
                """SELECT origem_id, noticia_id, usuario_id, uf_id, data FROM "Origem";""",
                reader => new LegacyOrigin(
                    reader.Int64("origem_id"),
                    reader.Int64("noticia_id"),
                    reader.Int64("usuario_id"),
                    reader.Int64("uf_id"),
                    reader.DateTimeValue("data"))),

            Query(connection,
                """SELECT comentario_id, usuario_id, noticia_id, comentario_pai_id, texto, data, status FROM "Comentario";""",
                reader => new LegacyComment(
                    reader.Int64("comentario_id"),
                    reader.Int64("usuario_id"),
                    reader.Int64("noticia_id"),
                    reader.NullableInt64("comentario_pai_id"),
                    reader.Text("texto"),
                    reader.DateTimeValue("data"),
                    reader.Text("status"))),

            Query(connection,
                """SELECT usuario_id, comentario_id FROM "Curtida_Comentario";""",
                reader => new LegacyCommentLike(
                    reader.Int64("usuario_id"),
                    reader.Int64("comentario_id"))),

            Query(connection,
                """SELECT usuario_id, noticia_id FROM "Curtida_Noticia";""",
                reader => new LegacyNewsLike(
                    reader.Int64("usuario_id"),
                    reader.Int64("noticia_id"))),

            Query(connection,
                """SELECT denuncia_id, comentario_id, usuario_id, motivo, data FROM "Denuncia_Comentario";""",
                reader => new LegacyCommentReport(
                    reader.Int64("denuncia_id"),
                    reader.Int64("comentario_id"),
                    reader.Int64("usuario_id"),
                    reader.Text("motivo"),
                    reader.DateTimeValue("data"))),

            Query(connection,
                """SELECT notificacao_id, usuario_id, comentario_id, tipo, quantidade, lida, data_atualizacao FROM "Notificacao";""",
                reader => new LegacyNotification(
                    reader.Int64("notificacao_id"),
                    reader.Int64("usuario_id"),
                    reader.Int64("comentario_id"),
                    reader.Text("tipo"),
                    reader.Int32("quantidade"),
                    reader.Boolean("lida"),
                    reader.DateTimeValue("data_atualizacao"))),

            Query(connection,
                """SELECT fonte_id, noticia_id, url, resumo FROM "Fonte_Consultada";""",
                reader => new LegacyConsultedSource(
                    reader.Int64("fonte_id"),
                    reader.Int64("noticia_id"),
                    reader.Text("url"),
                    reader.Text("resumo"))),

            Query(connection,
                """SELECT noticia_id, noticia_similar_id, similaridade, data FROM "Noticia_Similar";""",
                reader => new LegacySimilarNews(
                    reader.Int64("noticia_id"),
                    reader.Int64("noticia_similar_id"),
                    reader.Decimal("similaridade"),
                    reader.DateTimeValue("data"))));
    }

    private static List<T> Query<T>(
        SqliteConnection connection,
        string sql,
        Func<SqliteDataReader, T> map)
    {
        using var command = connection.CreateCommand();
        command.CommandText = sql;

        using var reader = command.ExecuteReader();
        var rows = new List<T>();

        while (reader.Read())
        {
            rows.Add(map(reader));
        }

        return rows;
    }
}

internal static class SqliteReaderExtensions
{
    public static long Int64(this SqliteDataReader reader, string name)
        => Convert.ToInt64(reader.GetValue(reader.GetOrdinal(name)), CultureInfo.InvariantCulture);

    public static long? NullableInt64(this SqliteDataReader reader, string name)
        => reader.IsDBNull(reader.GetOrdinal(name))
            ? null
            : reader.Int64(name);

    public static int Int32(this SqliteDataReader reader, string name)
        => checked((int)reader.Int64(name));

    public static string Text(this SqliteDataReader reader, string name)
        => Convert.ToString(reader.GetValue(reader.GetOrdinal(name)), CultureInfo.InvariantCulture) ?? string.Empty;

    public static string? NullableText(this SqliteDataReader reader, string name)
        => reader.IsDBNull(reader.GetOrdinal(name)) ? null : reader.Text(name);

    public static bool Boolean(this SqliteDataReader reader, string name)
        => reader.Int64(name) != 0;

    public static bool? NullableBoolean(this SqliteDataReader reader, string name)
        => reader.IsDBNull(reader.GetOrdinal(name)) ? null : reader.Boolean(name);

    public static decimal Decimal(this SqliteDataReader reader, string name)
        => Convert.ToDecimal(reader.GetValue(reader.GetOrdinal(name)), CultureInfo.InvariantCulture);

    public static decimal? NullableDecimal(this SqliteDataReader reader, string name)
        => reader.IsDBNull(reader.GetOrdinal(name)) ? null : reader.Decimal(name);

    public static DateTime DateTimeValue(this SqliteDataReader reader, string name)
        => ParseDateTime(reader.GetValue(reader.GetOrdinal(name)));

    public static DateTime? NullableDateTimeValue(this SqliteDataReader reader, string name)
        => reader.IsDBNull(reader.GetOrdinal(name)) ? null : reader.DateTimeValue(name);

    private static DateTime ParseDateTime(object value)
    {
        if (value is DateTime dateTime)
        {
            return dateTime;
        }

        var text = Convert.ToString(value, CultureInfo.InvariantCulture);

        if (string.IsNullOrWhiteSpace(text))
        {
            throw new InvalidOperationException("Valor de data vazio no SQLite de origem.");
        }

        return System.DateTime.Parse(
            text,
            CultureInfo.InvariantCulture,
            DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal);
    }
}
