using System.Net;
using System.Text.Json;
using FnBook.AuthTests.Infrastructure;
using FnBook.Infrastructure.Security;

namespace FnBook.AuthTests.Authorization;

/// <summary>
/// Perfil admin: definido por "Admin:Emails" (ou por outro admin), administra qualquer
/// recurso e é o único que escreve nos dados de referência e modera denúncias.
/// </summary>
[Trait("Area", "Autorizacao")]
public class AdminTests : IClassFixture<FnBookApiFactory>
{
    private readonly FnBookApiFactory _api;

    public AdminTests(FnBookApiFactory api) => _api = api;

    private async Task<(NewsView News, CommentView Comment)> PublishAsync(FrontendClient author)
    {
        var news = await FrontendClient.ReadAsync<NewsView>(await author.PostAsync(ApiRoutes.News, TestData.NewNews()));
        var comment = await FrontendClient.ReadAsync<CommentView>(
            await author.PostAsync(ApiRoutes.Comments, TestData.NewComment(news.Id)));
        return (news, comment);
    }

    // ---------- Configuração ----------

    [Fact]
    public async Task Emails_de_Admin_Emails_sao_promovidos_mesmo_com_espacos_e_maiusculas()
    {
        var user = _api.CreateFrontend();
        var (request, _) = await user.RegisterAndLoginAsync();

        var promoted = await _api.WithDbAsync(db =>
            AdminBootstrapper.PromoteConfiguredAdminsAsync(db, ["", null, $"  {request.Email.ToUpperInvariant()} "]));

        Assert.Equal(1, promoted);
        Assert.Equal("admin", (await _api.FindUserByEmailAsync(request.Email))!.UserType);
    }

    [Fact]
    public async Task Token_do_admin_traz_o_perfil_admin()
    {
        var (admin, _) = await _api.CreateAdminAsync();

        var me = await FrontendClient.ReadAsync<MeResponse>(await admin.GetAsync(ApiRoutes.Me));

        Assert.Equal("admin", me.UserType);
    }

    // ---------- Usuários ----------

    [Fact]
    public async Task Admin_lista_usuarios_com_email()
    {
        var (admin, _) = await _api.CreateAdminAsync();

        var response = await admin.GetAsync(ApiRoutes.Users);

        await Expect.StatusAsync(response, HttpStatusCode.OK);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.All(json.RootElement.EnumerateArray(), u => Assert.True(u.TryGetProperty("email", out _)));
    }

    [Fact]
    public async Task Admin_pode_editar_e_apagar_qualquer_usuario()
    {
        var (admin, _) = await _api.CreateAdminAsync();
        var alice = _api.CreateFrontend();
        var (_, aliceSession) = await alice.RegisterAndLoginAsync();

        var update = await admin.PutAsync(ApiRoutes.User(aliceSession.User.Id), new
        {
            name = "Nome moderado",
            email = aliceSession.User.Email
        });
        var delete = await admin.DeleteAsync(ApiRoutes.User(aliceSession.User.Id));

        await Expect.StatusAsync(update, HttpStatusCode.OK);
        await Expect.StatusAsync(delete, HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task Admin_troca_o_perfil_de_um_usuario_e_o_novo_login_reflete_a_troca()
    {
        var (admin, _) = await _api.CreateAdminAsync();
        var alice = _api.CreateFrontend();
        var (aliceRequest, aliceSession) = await alice.RegisterAndLoginAsync();

        var response = await admin.PutAsync($"{ApiRoutes.User(aliceSession.User.Id)}/role", new { userType = "admin" });

        await Expect.StatusAsync(response, HttpStatusCode.OK);
        var relogin = await alice.LoginAsync(aliceRequest.Email, aliceRequest.Password);
        Assert.Equal("admin", TestTokens.Decode(relogin.AccessToken).Payload.GetProperty("role").GetString());
    }

    [Fact]
    public async Task Usuario_comum_nao_troca_perfil_de_ninguem()
    {
        var alice = _api.CreateFrontend();
        var (_, session) = await alice.RegisterAndLoginAsync();

        var response = await alice.PutAsync($"{ApiRoutes.User(session.User.Id)}/role", new { userType = "admin" });

        await Expect.StatusAsync(response, HttpStatusCode.Forbidden);
    }

    [Theory]
    [InlineData("")]
    [InlineData("superadmin")]
    [InlineData("member")]
    public async Task Perfil_desconhecido_retorna_400(string role)
    {
        var (admin, adminSession) = await _api.CreateAdminAsync();

        var response = await admin.PutAsync($"{ApiRoutes.User(adminSession.User.Id)}/role", new { userType = role });

        await Expect.StatusAsync(response, HttpStatusCode.BadRequest);
    }

    // ---------- Moderação ----------

    [Fact]
    public async Task Admin_pode_apagar_comentario_e_noticia_de_qualquer_usuario()
    {
        var (admin, _) = await _api.CreateAdminAsync();
        var alice = _api.CreateFrontend();
        await alice.RegisterAndLoginAsync();
        var (news, comment) = await PublishAsync(alice);

        await Expect.StatusAsync(await admin.DeleteAsync(ApiRoutes.Comment(comment.Id)), HttpStatusCode.NoContent);
        await Expect.StatusAsync(await admin.DeleteAsync(ApiRoutes.NewsItem(news.Id)), HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task Qualquer_usuario_denuncia_em_seu_nome_mas_so_admin_consulta_as_denuncias()
    {
        var (admin, _) = await _api.CreateAdminAsync();
        var alice = _api.CreateFrontend();
        var bob = _api.CreateFrontend();
        var (_, aliceSession) = await alice.RegisterAndLoginAsync();
        var (_, bobSession) = await bob.RegisterAndLoginAsync();
        var (_, comment) = await PublishAsync(alice);

        var report = await bob.PostAsync("/api/CommentReports",
            new { commentId = comment.Id, userId = aliceSession.User.Id, reason = "Spam" });

        await Expect.StatusAsync(report, HttpStatusCode.Created);
        using (var json = JsonDocument.Parse(await report.Content.ReadAsStringAsync()))
            Assert.Equal(bobSession.User.Id, json.RootElement.GetProperty("userId").GetGuid());

        await Expect.StatusAsync(await bob.GetAsync("/api/CommentReports"), HttpStatusCode.Forbidden);
        await Expect.StatusAsync(await admin.GetAsync("/api/CommentReports"), HttpStatusCode.OK);
    }

    // ---------- Dados de referência ----------

    public static TheoryData<string, object> ReferenceWrites => new()
    {
        { ApiRoutes.Categories, new { name = "Categoria" } },
        { ApiRoutes.Ufs, new { sigla = "ZZ", nome = "Teste" } },
        { "/api/NewsOrigins", new { userId = Guid.NewGuid(), newsId = Guid.NewGuid(), ufId = Guid.NewGuid(), date = DateTime.UtcNow } },
        { "/api/ConsultedSources", new { newsId = Guid.NewGuid(), url = "https://example.com", summary = "Resumo" } },
        { "/api/SimilarNews", new { newsId = Guid.NewGuid(), similarNewsId = Guid.NewGuid(), similarity = 0.5 } },
        { ApiRoutes.Notifications, new { userId = Guid.NewGuid(), commentId = Guid.NewGuid(), type = "resposta" } }
    };

    [Theory]
    [MemberData(nameof(ReferenceWrites))]
    public async Task Usuario_comum_nao_escreve_dados_de_referencia(string url, object body)
    {
        var user = _api.CreateFrontend();
        await user.RegisterAndLoginAsync();

        var response = await user.PostAsync(url, body);

        await Expect.StatusAsync(response, HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Admin_cria_edita_e_apaga_categoria()
    {
        var (admin, _) = await _api.CreateAdminAsync();

        var created = await admin.PostAsync(ApiRoutes.Categories, new { name = $"Cat {Guid.NewGuid():N}" });
        await Expect.StatusAsync(created, HttpStatusCode.Created);
        var id = JsonDocument.Parse(await created.Content.ReadAsStringAsync()).RootElement.GetProperty("id").GetGuid();

        await Expect.StatusAsync(await admin.PutAsync($"{ApiRoutes.Categories}/{id}", new { name = "Renomeada" }), HttpStatusCode.OK);
        await Expect.StatusAsync(await admin.DeleteAsync($"{ApiRoutes.Categories}/{id}"), HttpStatusCode.NoContent);
    }

    // ---------- Notificações ----------

    [Fact]
    public async Task Notificacao_criada_pelo_admin_so_e_lida_e_marcada_pelo_destinatario()
    {
        var (admin, _) = await _api.CreateAdminAsync();
        var alice = _api.CreateFrontend();
        var bob = _api.CreateFrontend();
        var (_, aliceSession) = await alice.RegisterAndLoginAsync();
        await bob.RegisterAndLoginAsync();
        var (_, comment) = await PublishAsync(alice);

        var created = await admin.PostAsync(ApiRoutes.Notifications,
            new { userId = aliceSession.User.Id, commentId = comment.Id, type = "resposta" });
        await Expect.StatusAsync(created, HttpStatusCode.Created);
        var id = JsonDocument.Parse(await created.Content.ReadAsStringAsync()).RootElement.GetProperty("id").GetGuid();

        var mine = await alice.GetAsync(ApiRoutes.NotificationsOf(aliceSession.User.Id));
        await Expect.StatusAsync(mine, HttpStatusCode.OK);
        Assert.Single(JsonDocument.Parse(await mine.Content.ReadAsStringAsync()).RootElement.EnumerateArray());

        await Expect.StatusAsync(await bob.GetAsync($"{ApiRoutes.Notifications}/{id}"), HttpStatusCode.Forbidden);
        await Expect.StatusAsync(await bob.SendAsync(HttpMethod.Patch, $"{ApiRoutes.Notifications}/{id}/read"), HttpStatusCode.Forbidden);
        await Expect.StatusAsync(await alice.SendAsync(HttpMethod.Patch, $"{ApiRoutes.Notifications}/{id}/read"), HttpStatusCode.OK);
        await Expect.StatusAsync(await alice.GetAsync(ApiRoutes.Notifications), HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Admin_nao_apaga_curtida_de_outro_usuario_mas_apaga_a_propria()
    {
        var (admin, adminSession) = await _api.CreateAdminAsync();
        var alice = _api.CreateFrontend();
        var (_, aliceSession) = await alice.RegisterAndLoginAsync();
        var (news, _) = await PublishAsync(alice);
        await Expect.StatusAsync(await alice.PostAsync(ApiRoutes.NewsLikes, new { newsId = news.Id }), HttpStatusCode.Created);

        var byAdmin = await admin.DeleteAsync($"{ApiRoutes.NewsLikes}/{news.Id}/{aliceSession.User.Id}");
        await Expect.StatusAsync(await admin.PostAsync(ApiRoutes.NewsLikes, new { newsId = news.Id }), HttpStatusCode.Created);
        var ownByAdmin = await admin.DeleteAsync($"{ApiRoutes.NewsLikes}/{news.Id}/{adminSession.User.Id}");

        await Expect.StatusAsync(byAdmin, HttpStatusCode.Forbidden, "admin não remove curtida de outra pessoa");
        await Expect.StatusAsync(ownByAdmin, HttpStatusCode.NoContent);
    }
}
