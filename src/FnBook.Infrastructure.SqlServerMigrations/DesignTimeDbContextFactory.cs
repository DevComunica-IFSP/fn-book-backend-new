using FnBook.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace FnBook.Infrastructure.SqlServerMigrations;

/// <summary>
/// Usado apenas pelas ferramentas do EF Core (dotnet ef) para gerar/aplicar
/// migrations do SQL Server. A connection string é um placeholder local e não
/// é usada em runtime; a API lê a conexão real de user-secrets ou variáveis de ambiente.
/// </summary>
public sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        var migrationsAssembly = typeof(DesignTimeDbContextFactory).Assembly.GetName().Name;

        // Permite aplicar migrations manualmente sem colocar segredos no repositório.
        // Sem a variável, usa apenas um placeholder local (não é usada em runtime).
        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection");

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            connectionString = "Server=localhost;Database=FnBook;Trusted_Connection=True;TrustServerCertificate=True";
        }

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer(connectionString, sql => sql.MigrationsAssembly(migrationsAssembly))
            .Options;

        return new AppDbContext(options);
    }
}
