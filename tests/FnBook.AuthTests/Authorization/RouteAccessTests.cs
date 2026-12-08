using System.Net;
using System.Reflection;
using FnBook.API.Controllers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using FnBook.AuthTests.Infrastructure;

namespace FnBook.AuthTests.Authorization;

/// <summary>
/// Quais rotas o visitante anônimo pode usar e quais exigem login
/// (regra documentada em API_ROUTES.md: leitura pública, escrita autenticada).
/// </summary>
[Trait("Area", "Autorizacao")]
public class RouteAccessTests : IClassFixture<FnBookApiFactory>
{
    private readonly FnBookApiFactory _api;

    public RouteAccessTests(FnBookApiFactory api) => _api = api;

    [Theory]
    [InlineData(ApiRoutes.News)]
    [InlineData(ApiRoutes.Comments)]
    [InlineData(ApiRoutes.Categories)]
    [InlineData(ApiRoutes.Ufs)]
    [InlineData("/api/ConsultedSources")]
    public async Task Leitura_publica_funciona_sem_login(string url)
    {
        var anonymous = _api.CreateFrontend();

        var response = await anonymous.GetAsync(url);

        await Expect.StatusAsync(response, HttpStatusCode.OK);
    }

    public static TheoryData<string, string> ProtectedRoutes => new()
    {
        { "GET", ApiRoutes.Me },
        { "GET", ApiRoutes.Users },
        { "GET", ApiRoutes.User(Guid.NewGuid()) },
        { "PUT", ApiRoutes.User(Guid.NewGuid()) },
        { "DELETE", ApiRoutes.User(Guid.NewGuid()) },
        { "POST", ApiRoutes.News },
        { "PUT", ApiRoutes.NewsItem(Guid.NewGuid()) },
        { "DELETE", ApiRoutes.NewsItem(Guid.NewGuid()) },
        { "PUT", ApiRoutes.NewsVerification(Guid.NewGuid()) },
        { "POST", ApiRoutes.Comments },
        { "PUT", ApiRoutes.Comment(Guid.NewGuid()) },
        { "DELETE", ApiRoutes.Comment(Guid.NewGuid()) },
        { "POST", ApiRoutes.Categories },
        { "POST", ApiRoutes.NewsLikes },
        { "GET", ApiRoutes.Notifications },
        { "GET", ApiRoutes.NotificationsOf(Guid.NewGuid()) },
        { "POST", "/api/CommentReports" },
        { "GET", "/api/NewsOrigins" }
    };

    [Theory]
    [MemberData(nameof(ProtectedRoutes))]
    public async Task Rota_protegida_sem_token_retorna_401(string method, string url)
    {
        var anonymous = _api.CreateFrontend();
        var body = method is "POST" or "PUT" ? new { } : null;

        var response = await anonymous.SendAsync(new HttpMethod(method), url, body);

        await Expect.StatusAsync(response, HttpStatusCode.Unauthorized);
    }

    [Theory]
    [MemberData(nameof(ProtectedRoutes))]
    public async Task Rota_protegida_com_token_expirado_retorna_401(string method, string url)
    {
        var frontend = _api.CreateFrontend();
        frontend.AccessToken = TestTokens.Create(new TestTokens.Spec { Expires = DateTime.UtcNow.AddMinutes(-5) });
        var body = method is "POST" or "PUT" ? new { } : null;

        var response = await frontend.SendAsync(new HttpMethod(method), url, body);

        await Expect.StatusAsync(response, HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Rota_inexistente_retorna_404_e_nao_401()
    {
        var anonymous = _api.CreateFrontend();

        var response = await anonymous.GetAsync("/api/RotaQueNaoExiste");

        await Expect.StatusAsync(response, HttpStatusCode.NotFound,
            "com FallbackPolicy autenticada o frontend não distingue 'rota errada' de 'sessão expirada'.");
    }

    /// <summary>
    /// Sem FallbackPolicy, um controller novo sem atributo ficaria público sem ninguém perceber.
    /// Este teste obriga cada controller a declarar a sua regra.
    /// </summary>
    [Fact]
    public void Todo_controller_declara_Authorize_ou_AllowAnonymous()
    {
        var controllers = typeof(AuthController).Assembly.GetTypes()
            .Where(t => t is { IsAbstract: false } && typeof(ControllerBase).IsAssignableFrom(t))
            .ToList();

        Assert.NotEmpty(controllers);
        var undeclared = controllers
            .Where(t => t.GetCustomAttribute<AuthorizeAttribute>() is null &&
                        t.GetCustomAttribute<AllowAnonymousAttribute>() is null)
            .Select(t => t.Name)
            .ToList();

        Assert.True(undeclared.Count == 0, $"Controllers sem regra de acesso: {string.Join(", ", undeclared)}");
    }
}
