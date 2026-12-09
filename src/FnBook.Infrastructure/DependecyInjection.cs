using FnBook.Application.Interfaces;
using FnBook.Application.Services;
using FnBook.Domain.Interfaces;
using FnBook.Infrastructure.Data;
using FnBook.Infrastructure.Security;
using FnBook.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace FnBook.Infrastructure;

public static class DatabaseProviders
{
    public const string Sqlite = "Sqlite";
    public const string SqlServer = "SqlServer";

    public const string SqlServerMigrationsAssembly = "FnBook.Infrastructure.SqlServerMigrations";
}

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var provider = configuration["Database:Provider"] ?? DatabaseProviders.Sqlite;
        var connectionString = configuration.GetConnectionString("DefaultConnection");

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "A connection string 'ConnectionStrings:DefaultConnection' não foi configurada. " +
                "Em desenvolvimento, use 'dotnet user-secrets'; em produção, defina a variável de ambiente " +
                "'ConnectionStrings__DefaultConnection'.");
        }

        services.AddDbContext<AppDbContext>(options =>
            ConfigureDatabase(options, provider, connectionString));

        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IUserService, UserService>();
        services.AddScoped<INewsRepository, NewsRepository>();
        services.AddScoped<INewsService, NewsService>();
        services.AddScoped<INewsOriginRepository, NewsOriginRepository>();
        services.AddScoped<INewsOriginService, NewsOriginService>();
        services.AddScoped<IUfRepository, UfRepository>();
        services.AddScoped<IUfService, UfService>();
        services.AddScoped<ICommentRepository, CommentRepository>();
        services.AddScoped<ICommentService, CommentService>();
        services.AddScoped<ICategoryRepository, CategoryRepository>();
        services.AddScoped<ICategoryService, CategoryService>();
        services.AddScoped<INewsLikeRepository, NewsLikeRepository>();
        services.AddScoped<INewsLikeService, NewsLikeService>();
        services.AddScoped<ICommentLikeRepository, CommentLikeRepository>();
        services.AddScoped<ICommentLikeService, CommentLikeService>();

        services.AddScoped<ICommentReportRepository, CommentReportRepository>();
        services.AddScoped<ICommentReportService, CommentReportService>();
        services.AddScoped<INotificationRepository, NotificationRepository>();
        services.AddScoped<INotificationService, NotificationService>();
        services.AddScoped<IConsultedSourceRepository, ConsultedSourceRepository>();
        services.AddScoped<IConsultedSourceService, ConsultedSourceService>();
        services.AddScoped<ISimilarNewsRepository, SimilarNewsRepository>();
        services.AddScoped<ISimilarNewsService, SimilarNewsService>();

        services.AddScoped<IPasswordHashService, PasswordHashService>();

        services.AddMemoryCache();
        services.TryAddSingleton(TimeProvider.System);
        services.Configure<LoginThrottleOptions>(configuration.GetSection(LoginThrottleOptions.SectionName));
        services.AddSingleton<ILoginThrottle, MemoryLoginThrottle>();

        return services;
    }

    private static void ConfigureDatabase(
        DbContextOptionsBuilder options,
        string provider,
        string connectionString)
    {
        if (provider.Equals(DatabaseProviders.SqlServer, StringComparison.OrdinalIgnoreCase))
        {
            options.UseSqlServer(connectionString, sql =>
            {
                sql.MigrationsAssembly(DatabaseProviders.SqlServerMigrationsAssembly);
                sql.EnableRetryOnFailure(
                    maxRetryCount: 5,
                    maxRetryDelay: TimeSpan.FromSeconds(10),
                    errorNumbersToAdd: null);
                sql.CommandTimeout(60);
            });

            return;
        }

        if (provider.Equals(DatabaseProviders.Sqlite, StringComparison.OrdinalIgnoreCase))
        {
            options.UseSqlite(connectionString);
            return;
        }

        throw new InvalidOperationException(
            $"Provider de banco de dados '{provider}' não suportado. " +
            $"Use '{DatabaseProviders.Sqlite}' ou '{DatabaseProviders.SqlServer}'.");
    }
}
