using System.Net;
using System.Text.Json;
using FnBook.AuthTests.Infrastructure;

namespace FnBook.AuthTests.Flows;

/// <summary>
/// Jornadas completas, na ordem em que o frontend chama a API.
/// Cada passo é verificado como a SPA verificaria (status, JSON camelCase, CORS).
/// </summary>
[Trait("Area", "Fluxo")]
public class FrontendJourneyTests : IClassFixture<FnBookApiFactory>
{
    private readonly FnBookApiFactory _api;

    public FrontendJourneyTests(FnBookApiFactory api) => _api = api;

    private static void AssertServedToFrontend(HttpResponseMessage response, string step)
    {
        Assert.True(
            response.Headers.TryGetValues("Access-Control-Allow-Origin", out var values) &&
            values.Contains(FnBookApiFactory.FrontendOrigin),
            $"[{step}] resposta sem Access-Control-Allow-Origin: o navegador bloquearia a leitura.");
    }

    private static async Task<HttpResponseMessage> Step(string name, Task<HttpResponseMessage> call, HttpStatusCode expected)
    {
        var response = await call;
        await Expect.StatusAsync(response, expected, $"passo '{name}' da jornada do frontend");
        AssertServedToFrontend(response, name);
        return response;
    }

    [Fact]
    public async Task Visitante_se_cadastra_loga_publica_comenta_edita_apaga_e_sai()
    {
        var spa = _api.CreateFrontend();
        var user = TestData.NewUser(name: "Maria Leitora");

        // 1. Visitante abre o site: notícias públicas carregam.
        var feed = await Step("feed anônimo", spa.GetAsync(ApiRoutes.News), HttpStatusCode.OK);
        Assert.Equal(JsonValueKind.Array, JsonDocument.Parse(await feed.Content.ReadAsStringAsync()).RootElement.ValueKind);

        // 2. SPA confere se há sessão: não há.
        await Step("checar sessão sem token", spa.GetAsync(ApiRoutes.Me), HttpStatusCode.Unauthorized);

        // 3. Cadastro.
        var registered = await FrontendClient.ReadAsync<UserView>(
            await Step("cadastro", spa.RegisterAsync(user), HttpStatusCode.Created));

        // 4. Login: guarda o token.
        var loginResponse = await Step("login", spa.LoginRawAsync(user.Email, user.Password), HttpStatusCode.OK);
        var session = await FrontendClient.ReadAsync<LoginResponse>(loginResponse);
        spa.AccessToken = session.AccessToken;
        Assert.Equal(registered.Id, session.User.Id);
        Assert.True(session.ExpiresAtUtc > DateTime.UtcNow);

        // 5. Recarrega a página: /me restaura a sessão a partir do token.
        var me = await FrontendClient.ReadAsync<MeResponse>(
            await Step("restaurar sessão", spa.GetAsync(ApiRoutes.Me), HttpStatusCode.OK));
        Assert.Equal(registered.Id, me.Id);
        Assert.Equal(user.Name, me.Name);
        Assert.Equal(user.Email, me.Email);

        // 6. Publica uma notícia.
        var news = await FrontendClient.ReadAsync<NewsView>(
            await Step("publicar notícia", spa.PostAsync(ApiRoutes.News, TestData.NewNews("Notícia da Maria")), HttpStatusCode.Created));

        // 7. Comenta na notícia.
        var comment = await FrontendClient.ReadAsync<CommentView>(
            await Step("comentar", spa.PostAsync(ApiRoutes.Comments, TestData.NewComment(news.Id, "Primeiro!")), HttpStatusCode.Created));
        Assert.Equal(me.Id, comment.UserId);
        Assert.Equal(news.Id, comment.NewsId);

        // 8. Outra aba anônima consegue ler o comentário.
        var anonymous = _api.CreateFrontend();
        await Step("ler comentário anônimo", anonymous.GetAsync(ApiRoutes.Comment(comment.Id)), HttpStatusCode.OK);

        // 9. Edita o próprio comentário.
        var edited = await FrontendClient.ReadAsync<CommentView>(await Step("editar comentário",
            spa.PutAsync(ApiRoutes.Comment(comment.Id), new { userId = me.Id, newsId = news.Id, text = "Primeiro! (editado)" }),
            HttpStatusCode.OK));
        Assert.Equal("Primeiro! (editado)", edited.Text);

        // 10. Apaga o próprio comentário.
        await Step("apagar comentário", spa.DeleteAsync(ApiRoutes.Comment(comment.Id)), HttpStatusCode.NoContent);
        await Step("comentário sumiu", spa.GetAsync(ApiRoutes.Comment(comment.Id)), HttpStatusCode.NotFound);

        // 11. Logout: o token é descartado e ações protegidas voltam a exigir login.
        spa.Logout();
        await Step("comentar após logout", spa.PostAsync(ApiRoutes.Comments, TestData.NewComment(news.Id)), HttpStatusCode.Unauthorized);
        await Step("sessão após logout", spa.GetAsync(ApiRoutes.Me), HttpStatusCode.Unauthorized);

        // 12. Login de novo gera um token novo.
        var again = await FrontendClient.ReadAsync<LoginResponse>(
            await Step("login novamente", spa.LoginRawAsync(user.Email, user.Password), HttpStatusCode.OK));
        Assert.NotEqual(session.AccessToken, again.AccessToken);
    }

    [Fact]
    public async Task Sessao_expirada_recebe_401_invalid_token_e_o_usuario_loga_de_novo()
    {
        var spa = _api.CreateFrontend();
        var user = TestData.NewUser();
        await Step("cadastro", spa.RegisterAsync(user), HttpStatusCode.Created);
        var session = await spa.LoginAsync(user.Email, user.Password);

        // Token guardado no localStorage expirou enquanto a aba estava fechada.
        spa.AccessToken = TestTokens.Create(new TestTokens.Spec
        {
            UserId = session.User.Id,
            Email = user.Email,
            Name = user.Name,
            Expires = DateTime.UtcNow.AddMinutes(-10)
        });

        var expired = await Step("chamada com token expirado", spa.GetAsync(ApiRoutes.Me), HttpStatusCode.Unauthorized);
        Assert.Contains("invalid_token", expired.Headers.WwwAuthenticate.ToString());

        // SPA redireciona para a tela de login.
        var renewed = await FrontendClient.ReadAsync<LoginResponse>(
            await Step("novo login", spa.LoginRawAsync(user.Email, user.Password), HttpStatusCode.OK));
        spa.AccessToken = renewed.AccessToken;

        await Step("sessão restaurada", spa.GetAsync(ApiRoutes.Me), HttpStatusCode.OK);
    }

    [Fact]
    public async Task Tela_de_login_mostra_erro_e_depois_aceita_a_senha_certa()
    {
        var spa = _api.CreateFrontend();
        var user = TestData.NewUser();
        await Step("cadastro", spa.RegisterAsync(user), HttpStatusCode.Created);

        var wrong = await Step("senha errada", spa.LoginRawAsync(user.Email, "errei-a-senha"), HttpStatusCode.Unauthorized);
        Assert.Equal("Email ou senha inválidos", (await FrontendClient.ReadAsync<ErrorResponse>(wrong)).Error);

        var invalid = await Step("e-mail mal digitado", spa.LoginRawAsync("maria@", user.Password), HttpStatusCode.BadRequest);
        Assert.Contains("errors", await invalid.Content.ReadAsStringAsync());

        await Step("senha certa", spa.LoginRawAsync(user.Email, user.Password), HttpStatusCode.OK);
    }

    [Fact]
    public async Task Cadastro_com_email_repetido_mostra_erro_legivel()
    {
        var spa = _api.CreateFrontend();
        var user = TestData.NewUser();
        await Step("primeiro cadastro", spa.RegisterAsync(user), HttpStatusCode.Created);

        var duplicate = await Step("cadastro repetido", spa.RegisterAsync(user), HttpStatusCode.BadRequest);

        var error = await FrontendClient.ReadAsync<ErrorResponse>(duplicate);
        Assert.False(string.IsNullOrWhiteSpace(error.Error));
    }

    [Fact]
    public async Task Dois_usuarios_cada_um_so_mexe_no_que_e_seu()
    {
        var maria = _api.CreateFrontend();
        var joao = _api.CreateFrontend();
        await maria.RegisterAndLoginAsync();
        await joao.RegisterAndLoginAsync();

        var news = await FrontendClient.ReadAsync<NewsView>(
            await Step("Maria publica", maria.PostAsync(ApiRoutes.News, TestData.NewNews()), HttpStatusCode.Created));
        var comment = await FrontendClient.ReadAsync<CommentView>(
            await Step("Maria comenta", maria.PostAsync(ApiRoutes.Comments, TestData.NewComment(news.Id)), HttpStatusCode.Created));

        await Step("João tenta apagar o comentário da Maria", joao.DeleteAsync(ApiRoutes.Comment(comment.Id)), HttpStatusCode.Forbidden);
        await Step("comentário da Maria continua lá", maria.GetAsync(ApiRoutes.Comment(comment.Id)), HttpStatusCode.OK);
        await Step("Maria apaga o próprio comentário", maria.DeleteAsync(ApiRoutes.Comment(comment.Id)), HttpStatusCode.NoContent);
    }
}
