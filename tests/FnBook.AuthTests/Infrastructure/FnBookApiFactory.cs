using FnBook.API.Controllers;
using FnBook.Domain.Entities;
using FnBook.Infrastructure.Data;
using FnBook.Infrastructure.Security;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace FnBook.AuthTests.Infrastructure;

/// <summary>
/// Sobe a API real (Program.cs, middlewares, controllers, EF Core e migrations)
/// em memória, com um banco SQLite isolado por instância.
///
/// O tipo <see cref="AuthController"/> é usado só como "marcador" do assembly da API,
/// para não exigir <c>public partial class Program</c> no código de produção.
/// </summary>
public class FnBookApiFactory : WebApplicationFactory<AuthController>
{
    public const string SigningKey = "FnBook-AuthTests-signing-key-with-more-than-32-bytes!";
    public const string Issuer = "FnBook.API.Tests";
    public const string Audience = "FnBook.Client.Tests";
    public const int ExpirationMinutes = 30;
    public const string FrontendOrigin = "http://localhost:5173";

    private readonly string _connectionString =
        $"Data Source=fnbook-auth-tests-{Guid.NewGuid():N};Mode=Memory;Cache=Shared";

    // Mantém o banco em memória vivo enquanto a factory existir.
    private readonly SqliteConnection _keepAlive;

    public FnBookApiFactory()
    {
        _keepAlive = new SqliteConnection(_connectionString);
        _keepAlive.Open();
    }

    /// <summary>Permite que fábricas derivadas troquem/omitam configurações (ex.: chave JWT inválida).</summary>
    protected virtual IDictionary<string, string?> Settings => new Dictionary<string, string?>
    {
        ["ConnectionStrings:DefaultConnection"] = _connectionString,
        ["Jwt:SigningKey"] = SigningKey,
        ["Jwt:Issuer"] = Issuer,
        ["Jwt:Audience"] = Audience,
        ["Jwt:ExpirationMinutes"] = ExpirationMinutes.ToString(),
        ["Cors:Origins:0"] = FrontendOrigin,
        // Fixo nos testes: LoginBruteForceTests conta com o bloqueio na 5ª senha errada.
        ["Login:MaxFailedAttempts"] = "5"
    };

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        foreach (var (key, value) in Settings)
            builder.UseSetting(key, value);
    }

    /// <summary>Cliente que se comporta como o frontend (Origin, JSON, token em memória).</summary>
    public FrontendClient CreateFrontend() => new(CreateClient(new WebApplicationFactoryClientOptions
    {
        AllowAutoRedirect = false
    }));

    public async Task<T> WithDbAsync<T>(Func<AppDbContext, Task<T>> action)
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        return await action(db);
    }

    public Task WithDbAsync(Func<AppDbContext, Task> action) =>
        WithDbAsync(async db => { await action(db); return true; });

    public Task<User?> FindUserByEmailAsync(string email) =>
        WithDbAsync(db => db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Email == email));

    /// <summary>
    /// Cadastra uma conta, promove a admin pelo mesmo caminho da inicialização
    /// (AdminBootstrapper / "Admin:Emails") e faz login com ela.
    /// </summary>
    public async Task<(FrontendClient Client, LoginResponse Session)> CreateAdminAsync()
    {
        var admin = CreateFrontend();
        var request = TestData.NewUser(name: "Admin de Teste");
        await Expect.StatusAsync(await admin.RegisterAsync(request), System.Net.HttpStatusCode.Created);
        await WithDbAsync(db => AdminBootstrapper.PromoteConfiguredAdminsAsync(db, [request.Email]));
        var session = await admin.LoginAsync(request.Email, request.Password);
        return (admin, session);
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
            _keepAlive.Dispose();
    }
}
