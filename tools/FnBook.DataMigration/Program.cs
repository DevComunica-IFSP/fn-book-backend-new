using FnBook.DataMigration;
using FnBook.Infrastructure;
using FnBook.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

try
{
    var options = MigrationOptions.Parse(args);

    Console.WriteLine($"Origem SQLite: {options.Source}");

    var legacy = LegacyData.Read(options.Source);
    var mapped = LegacyDataMapper.Map(legacy);

    PrintSummary(legacy, mapped);

    if (options.DryRun)
    {
        Console.WriteLine("Dry-run concluído: nenhuma alteração foi feita no destino.");
        return 0;
    }

    var configuration = new ConfigurationBuilder()
        .AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Database:Provider"] = options.TargetProvider,
            ["ConnectionStrings:DefaultConnection"] = options.TargetConnectionString
        })
        .Build();

    var services = new ServiceCollection();
    services.AddInfrastructure(configuration);

    await using var provider = services.BuildServiceProvider(new ServiceProviderOptions
    {
        ValidateOnBuild = true,
        ValidateScopes = true
    });

    using var scope = provider.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

    Console.WriteLine($"Destino: {options.TargetProvider}");
    Console.WriteLine("Aplicando migrations no destino...");
    await db.Database.MigrateAsync();

    // O SQL Server usa retry automático; transações explícitas precisam ser
    // executadas dentro da execution strategy do EF Core.
    var strategy = db.Database.CreateExecutionStrategy();

    await strategy.ExecuteAsync(async () =>
    {
        db.ChangeTracker.Clear();

        await using var transaction = await db.Database.BeginTransactionAsync();

        var existingRows = await CountRowsAsync(db);

        if (existingRows > 0 && !options.Overwrite)
        {
            throw new InvalidOperationException(
                $"O destino já possui {existingRows} registros. " +
                "Use --overwrite para limpar o destino antes de importar.");
        }

        if (existingRows > 0)
        {
            Console.WriteLine("Limpando dados existentes no destino (--overwrite)...");
            await ClearAsync(db);
        }

        Console.WriteLine("Importando dados...");
        await InsertAsync(db, mapped);

        await transaction.CommitAsync();
    });

    await VerifyAsync(db, mapped);

    Console.WriteLine("Migração concluída com sucesso.");
    return 0;
}
catch (Exception exception)
{
    Console.Error.WriteLine($"ERRO: {exception.Message}");
    return 1;
}

static void PrintSummary(LegacyData legacy, MappedData mapped)
{
    Console.WriteLine("Registros lidos do SQLite:");
    Console.WriteLine($"  Uf: {mapped.Ufs.Count}");
    Console.WriteLine($"  Categoria: {mapped.Categories.Count}");
    Console.WriteLine($"  Usuario: {mapped.Users.Count}");
    Console.WriteLine($"  Noticia: {mapped.News.Count}");
    Console.WriteLine($"  Origem: {mapped.Origins.Count}");
    Console.WriteLine($"  Comentario: {mapped.Comments.Count}");
    Console.WriteLine($"  Curtida_Comentario: {mapped.CommentLikes.Count}");
    Console.WriteLine($"  Curtida_Noticia: {mapped.NewsLikes.Count}");
    Console.WriteLine($"  Denuncia_Comentario: {mapped.CommentReports.Count}");
    Console.WriteLine($"  Notificacao: {mapped.Notifications.Count}");
    Console.WriteLine($"  Fonte_Consultada: {mapped.ConsultedSources.Count}");
    Console.WriteLine($"  Noticia_Similar: {mapped.SimilarNews.Count}");

    var hiddenComments = legacy.Comments.Count(comment => comment.Status == "oculto");

    if (hiddenComments > 0)
    {
        Console.WriteLine(
            $"  Aviso: {hiddenComments} comentário(s) com status 'oculto' serão importados como " +
            "comentários normais, pois o modelo atual não possui moderação.");
    }

    Console.WriteLine("IDs inteiros do SQLite serão convertidos em GUIDs determinísticos no destino.");
}

static async Task<int> CountRowsAsync(AppDbContext db)
{
    return await db.Ufs.CountAsync()
        + await db.Categories.CountAsync()
        + await db.Users.CountAsync()
        + await db.News.CountAsync()
        + await db.NewsOrigins.CountAsync()
        + await db.Comments.CountAsync()
        + await db.CommentLikes.CountAsync()
        + await db.NewsLikes.CountAsync()
        + await db.CommentReports.CountAsync()
        + await db.Notifications.CountAsync()
        + await db.ConsultedSources.CountAsync()
        + await db.SimilarNews.CountAsync();
}

static async Task ClearAsync(AppDbContext db)
{
    // Ordem inversa das dependências para respeitar as chaves estrangeiras.
    await db.SimilarNews.ExecuteDeleteAsync();
    await db.ConsultedSources.ExecuteDeleteAsync();
    await db.Notifications.ExecuteDeleteAsync();
    await db.CommentReports.ExecuteDeleteAsync();
    await db.CommentLikes.ExecuteDeleteAsync();
    await db.NewsLikes.ExecuteDeleteAsync();
    await db.Comments.ExecuteDeleteAsync();
    await db.NewsOrigins.ExecuteDeleteAsync();
    await db.News.ExecuteDeleteAsync();
    await db.Users.ExecuteDeleteAsync();
    await db.Categories.ExecuteDeleteAsync();
    await db.Ufs.ExecuteDeleteAsync();
}

static async Task InsertAsync(AppDbContext db, MappedData mapped)
{
    // As entidades são gravadas em grupos para respeitar as dependências entre tabelas.
    await db.Ufs.AddRangeAsync(mapped.Ufs);
    await db.Categories.AddRangeAsync(mapped.Categories);
    await db.Users.AddRangeAsync(mapped.Users);
    await db.SaveChangesAsync();

    await db.News.AddRangeAsync(mapped.News);
    await db.SaveChangesAsync();

    await db.Comments.AddRangeAsync(mapped.Comments);
    await db.SaveChangesAsync();

    await db.NewsOrigins.AddRangeAsync(mapped.Origins);
    await db.CommentLikes.AddRangeAsync(mapped.CommentLikes);
    await db.NewsLikes.AddRangeAsync(mapped.NewsLikes);
    await db.CommentReports.AddRangeAsync(mapped.CommentReports);
    await db.Notifications.AddRangeAsync(mapped.Notifications);
    await db.ConsultedSources.AddRangeAsync(mapped.ConsultedSources);
    await db.SimilarNews.AddRangeAsync(mapped.SimilarNews);
    await db.SaveChangesAsync();
}

static async Task VerifyAsync(AppDbContext db, MappedData mapped)
{
    var checks = new List<(string Name, int Expected, int Actual)>
    {
        ("Uf", mapped.Ufs.Count, await db.Ufs.CountAsync()),
        ("Categoria", mapped.Categories.Count, await db.Categories.CountAsync()),
        ("Usuario", mapped.Users.Count, await db.Users.CountAsync()),
        ("Noticia", mapped.News.Count, await db.News.CountAsync()),
        ("Origem", mapped.Origins.Count, await db.NewsOrigins.CountAsync()),
        ("Comentario", mapped.Comments.Count, await db.Comments.CountAsync()),
        ("Curtida_Comentario", mapped.CommentLikes.Count, await db.CommentLikes.CountAsync()),
        ("Curtida_Noticia", mapped.NewsLikes.Count, await db.NewsLikes.CountAsync()),
        ("Denuncia_Comentario", mapped.CommentReports.Count, await db.CommentReports.CountAsync()),
        ("Notificacao", mapped.Notifications.Count, await db.Notifications.CountAsync()),
        ("Fonte_Consultada", mapped.ConsultedSources.Count, await db.ConsultedSources.CountAsync()),
        ("Noticia_Similar", mapped.SimilarNews.Count, await db.SimilarNews.CountAsync())
    };

    Console.WriteLine("Verificação de contagem no destino:");

    foreach (var check in checks)
    {
        if (check.Expected != check.Actual)
        {
            throw new InvalidOperationException(
                $"Tabela {check.Name}: esperado {check.Expected}, encontrado {check.Actual}.");
        }

        Console.WriteLine($"  {check.Name}: {check.Actual}");
    }
}
