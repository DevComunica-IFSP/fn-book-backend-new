using System.Net;
using System.Text.Json;
using FnBook.AuthTests.Infrastructure;

namespace FnBook.AuthTests.Authorization;

/// <summary>
/// Estar logado não basta: um usuário só pode alterar/apagar o que é dele.
/// Esperado: 403 Forbidden ao mexer em recurso de outra pessoa.
/// </summary>
[Trait("Area", "Autorizacao")]
public class OwnershipTests : IClassFixture<FnBookApiFactory>
{
    private readonly FnBookApiFactory _api;

    public OwnershipTests(FnBookApiFactory api) => _api = api;

    private async Task<(FrontendClient Alice, LoginResponse AliceSession, FrontendClient Bob, LoginResponse BobSession)> TwoUsersAsync()
    {
        var alice = _api.CreateFrontend();
        var bob = _api.CreateFrontend();
        var (_, aliceSession) = await alice.RegisterAndLoginAsync();
        var (_, bobSession) = await bob.RegisterAndLoginAsync();
        return (alice, aliceSession, bob, bobSession);
    }

    private static async Task<(NewsView News, CommentView Comment)> AliceCommentsAsync(FrontendClient alice)
    {
        var newsResponse = await alice.PostAsync(ApiRoutes.News, TestData.NewNews());
        await Expect.StatusAsync(newsResponse, HttpStatusCode.Created);
        var news = await FrontendClient.ReadAsync<NewsView>(newsResponse);

        var commentResponse = await alice.PostAsync(ApiRoutes.Comments, TestData.NewComment(news.Id, "comentário da Alice"));
        await Expect.StatusAsync(commentResponse, HttpStatusCode.Created);
        return (news, await FrontendClient.ReadAsync<CommentView>(commentResponse));
    }

    // ---------- Usuários ----------

    [Fact]
    public async Task Usuario_nao_pode_editar_o_perfil_de_outro()
    {
        var (_, alice, bob, _) = await TwoUsersAsync();

        var response = await bob.PutAsync(ApiRoutes.User(alice.User.Id), new
        {
            name = "Alice hackeada",
            email = alice.User.Email,
            userType = alice.User.UserType
        });

        await Expect.StatusAsync(response, HttpStatusCode.Forbidden);
        var stored = await _api.FindUserByEmailAsync(alice.User.Email);
        Assert.Equal(alice.User.Name, stored!.Name);
    }

    [Fact]
    public async Task Usuario_nao_pode_apagar_a_conta_de_outro()
    {
        var (_, alice, bob, _) = await TwoUsersAsync();

        var response = await bob.DeleteAsync(ApiRoutes.User(alice.User.Id));

        await Expect.StatusAsync(response, HttpStatusCode.Forbidden);
        Assert.NotNull(await _api.FindUserByEmailAsync(alice.User.Email));
    }

    [Fact]
    public async Task Usuario_pode_editar_o_proprio_perfil()
    {
        var alice = _api.CreateFrontend();
        var (_, session) = await alice.RegisterAndLoginAsync();

        var response = await alice.PutAsync(ApiRoutes.User(session.User.Id), new
        {
            name = "Alice Atualizada",
            email = session.User.Email,
            userType = session.User.UserType
        });

        await Expect.StatusAsync(response, HttpStatusCode.OK);
        Assert.Equal("Alice Atualizada", (await FrontendClient.ReadAsync<UserView>(response)).Name);
    }

    [Fact]
    public async Task Usuario_nao_pode_se_promover_a_admin_editando_o_proprio_perfil()
    {
        var alice = _api.CreateFrontend();
        var (_, session) = await alice.RegisterAndLoginAsync();

        var response = await alice.PutAsync(ApiRoutes.User(session.User.Id), new
        {
            name = session.User.Name,
            email = session.User.Email,
            userType = "admin"
        });

        var stored = await _api.FindUserByEmailAsync(session.User.Email);
        Assert.False(
            string.Equals(stored!.UserType, "admin", StringComparison.OrdinalIgnoreCase),
            $"Escalada de privilégio: PUT /api/Users/{{id}} respondeu {(int)response.StatusCode} e gravou userType='admin'.");
    }

    // ---------- Comentários ----------

    [Fact]
    public async Task Usuario_nao_pode_editar_comentario_de_outro()
    {
        var (alice, _, bob, _) = await TwoUsersAsync();
        var (news, comment) = await AliceCommentsAsync(alice);

        var response = await bob.PutAsync(ApiRoutes.Comment(comment.Id), new
        {
            newsId = news.Id,
            text = "Bob editou o comentário da Alice"
        });

        await Expect.StatusAsync(response, HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Usuario_nao_pode_apagar_comentario_de_outro()
    {
        var (alice, _, bob, _) = await TwoUsersAsync();
        var (_, comment) = await AliceCommentsAsync(alice);

        var response = await bob.DeleteAsync(ApiRoutes.Comment(comment.Id));

        await Expect.StatusAsync(response, HttpStatusCode.Forbidden);
        await Expect.StatusAsync(await alice.GetAsync(ApiRoutes.Comment(comment.Id)), HttpStatusCode.OK);
    }

    [Fact]
    public async Task Autor_pode_apagar_o_proprio_comentario()
    {
        var alice = _api.CreateFrontend();
        await alice.RegisterAndLoginAsync();
        var (_, comment) = await AliceCommentsAsync(alice);

        var response = await alice.DeleteAsync(ApiRoutes.Comment(comment.Id));

        await Expect.StatusAsync(response, HttpStatusCode.NoContent);
    }

    // ---------- Notícias ----------

    [Fact]
    public async Task Usuario_nao_pode_apagar_noticia_de_outro()
    {
        var (alice, _, bob, _) = await TwoUsersAsync();
        var (news, _) = await AliceCommentsAsync(alice);

        var response = await bob.DeleteAsync(ApiRoutes.NewsItem(news.Id));

        await Expect.StatusAsync(response, HttpStatusCode.Forbidden);
    }

    // ---------- Dados privados ----------

    [Fact]
    public async Task Usuario_nao_pode_ler_notificacoes_de_outro()
    {
        var (_, alice, bob, _) = await TwoUsersAsync();

        var response = await bob.GetAsync(ApiRoutes.NotificationsOf(alice.User.Id));

        await Expect.StatusAsync(response, HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Usuario_comum_lista_apenas_perfis_publicos_sem_email()
    {
        var (_, _, bob, _) = await TwoUsersAsync();

        var response = await bob.GetAsync(ApiRoutes.Users);

        await Expect.StatusAsync(response, HttpStatusCode.OK);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.NotEmpty(json.RootElement.EnumerateArray());
        Assert.All(json.RootElement.EnumerateArray(), user =>
            Assert.False(user.TryGetProperty("email", out _), "Perfil público não pode expor o e-mail."));
    }

    [Fact]
    public async Task Perfil_de_outro_usuario_vem_sem_email_e_o_proprio_vem_completo()
    {
        var (alice, aliceSession, bob, _) = await TwoUsersAsync();

        var other = await bob.GetAsync(ApiRoutes.User(aliceSession.User.Id));
        var own = await alice.GetAsync(ApiRoutes.User(aliceSession.User.Id));

        await Expect.StatusAsync(other, HttpStatusCode.OK);
        await Expect.StatusAsync(own, HttpStatusCode.OK);
        Assert.False(JsonDocument.Parse(await other.Content.ReadAsStringAsync()).RootElement.TryGetProperty("email", out _));
        Assert.Equal(aliceSession.User.Email,
            JsonDocument.Parse(await own.Content.ReadAsStringAsync()).RootElement.GetProperty("email").GetString());
    }

    [Fact]
    public async Task Usuario_nao_pode_apagar_curtida_de_outro()
    {
        var (alice, aliceSession, bob, _) = await TwoUsersAsync();
        var (news, _) = await AliceCommentsAsync(alice);
        await Expect.StatusAsync(await alice.PostAsync(ApiRoutes.NewsLikes, new { newsId = news.Id }), HttpStatusCode.Created);

        var byBob = await bob.DeleteAsync($"{ApiRoutes.NewsLikes}/{news.Id}/{aliceSession.User.Id}");
        var byAlice = await alice.DeleteAsync($"{ApiRoutes.NewsLikes}/{news.Id}/{aliceSession.User.Id}");

        await Expect.StatusAsync(byBob, HttpStatusCode.Forbidden);
        await Expect.StatusAsync(byAlice, HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task Resposta_403_tem_o_mesmo_formato_de_erro_da_API()
    {
        var (_, alice, bob, _) = await TwoUsersAsync();

        var response = await bob.DeleteAsync(ApiRoutes.User(alice.User.Id));

        await Expect.StatusAsync(response, HttpStatusCode.Forbidden);
        var error = await FrontendClient.ReadAsync<ErrorResponse>(response);
        Assert.False(string.IsNullOrWhiteSpace(error.Error));
    }
}
