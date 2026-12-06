using System.Net;
using FnBook.AuthTests.Infrastructure;

namespace FnBook.AuthTests.Cors;

/// <summary>
/// O navegador só deixa o frontend ler as respostas (inclusive 401) se o CORS estiver certo.
/// </summary>
[Trait("Area", "CORS")]
public class CorsTests : IClassFixture<FnBookApiFactory>
{
    private const string AllowOrigin = "Access-Control-Allow-Origin";
    private readonly FnBookApiFactory _api;

    public CorsTests(FnBookApiFactory api) => _api = api;

    private async Task<HttpResponseMessage> PreflightAsync(string origin, string url, string method, string headers)
    {
        var client = _api.CreateClient();
        var request = new HttpRequestMessage(HttpMethod.Options, url);
        request.Headers.TryAddWithoutValidation("Origin", origin);
        request.Headers.TryAddWithoutValidation("Access-Control-Request-Method", method);
        request.Headers.TryAddWithoutValidation("Access-Control-Request-Headers", headers);
        return await client.SendAsync(request);
    }

    private static string? Header(HttpResponseMessage response, string name) =>
        response.Headers.TryGetValues(name, out var values) ? string.Join(",", values) : null;

    [Fact]
    public async Task Preflight_do_login_a_partir_do_frontend_e_permitido()
    {
        var response = await PreflightAsync(FnBookApiFactory.FrontendOrigin, ApiRoutes.Login, "POST", "content-type");

        Assert.True(response.IsSuccessStatusCode, $"Preflight retornou {(int)response.StatusCode}.");
        Assert.Equal(FnBookApiFactory.FrontendOrigin, Header(response, AllowOrigin));
        Assert.Contains("content-type", Header(response, "Access-Control-Allow-Headers") ?? "", StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Preflight_com_cabecalho_Authorization_e_permitido()
    {
        var response = await PreflightAsync(FnBookApiFactory.FrontendOrigin, ApiRoutes.Me, "GET", "authorization");

        Assert.True(response.IsSuccessStatusCode, $"Preflight retornou {(int)response.StatusCode}.");
        Assert.Equal(FnBookApiFactory.FrontendOrigin, Header(response, AllowOrigin));
        Assert.Contains("authorization", Header(response, "Access-Control-Allow-Headers") ?? "", StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("PUT")]
    [InlineData("PATCH")]
    [InlineData("DELETE")]
    public async Task Preflight_permite_os_metodos_usados_pelo_frontend(string method)
    {
        var response = await PreflightAsync(FnBookApiFactory.FrontendOrigin, ApiRoutes.Comments, method, "authorization,content-type");

        Assert.Contains(method, Header(response, "Access-Control-Allow-Methods") ?? "");
    }

    [Fact]
    public async Task Origem_desconhecida_nao_recebe_permissao_de_CORS()
    {
        var response = await PreflightAsync("https://site-malicioso.example", ApiRoutes.Login, "POST", "content-type");

        Assert.Null(Header(response, AllowOrigin));
    }

    [Fact]
    public async Task Resposta_401_tambem_tem_cabecalho_CORS_para_o_frontend_conseguir_ler()
    {
        var frontend = _api.CreateFrontend();

        var response = await frontend.GetAsync(ApiRoutes.Me);

        await Expect.StatusAsync(response, HttpStatusCode.Unauthorized);
        Assert.Equal(FnBookApiFactory.FrontendOrigin, Header(response, AllowOrigin));
    }

    [Fact]
    public async Task Resposta_de_login_tem_cabecalho_CORS()
    {
        var frontend = _api.CreateFrontend();
        var user = TestData.NewUser();
        await frontend.RegisterAsync(user);

        var response = await frontend.LoginRawAsync(user.Email, user.Password);

        await Expect.StatusAsync(response, HttpStatusCode.OK);
        Assert.Equal(FnBookApiFactory.FrontendOrigin, Header(response, AllowOrigin));
    }
}
