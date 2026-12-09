using System.Net;
using FnBook.AuthTests.Infrastructure;

namespace FnBook.AuthTests.Features;

[Trait("Area", "Funcionalidades")]
public class FrontendFeaturesTests : IClassFixture<FnBookApiFactory>
{
    private readonly FnBookApiFactory _api;

    public FrontendFeaturesTests(FnBookApiFactory api) => _api = api;

    private static async Task<T> CreatedAsync<T>(Task<HttpResponseMessage> request)
    {
        var response = await request;
        await Expect.StatusAsync(response, HttpStatusCode.Created);
        return await FrontendClient.ReadAsync<T>(response);
    }

    private static Task<NewsView> CreateNewsAsync(FrontendClient author) =>
        CreatedAsync<NewsView>(author.PostAsync(ApiRoutes.News, TestData.NewNews()));

    private static Task<CommentView> CommentAsync(FrontendClient author, Guid newsId, Guid? parentCommentId = null) =>
        CreatedAsync<CommentView>(author.PostAsync(ApiRoutes.Comments, new { newsId, text = "Comentário", parentCommentId }));

    private static async Task<List<NotificationView>> NotificationsAsync(FrontendClient client, Guid userId)
    {
        var response = await client.GetAsync(ApiRoutes.NotificationsOf(userId));
        await Expect.StatusAsync(response, HttpStatusCode.OK);
        return await FrontendClient.ReadAsync<List<NotificationView>>(response);
    }

    [Fact]
    public async Task Titulo_com_mais_de_255_caracteres_retorna_400_com_mensagem()
    {
        var author = _api.CreateFrontend();
        await author.RegisterAndLoginAsync();

        var response = await author.PostAsync(ApiRoutes.News, new { title = new string('a', 256), text = "Texto" });

        await Expect.StatusAsync(response, HttpStatusCode.BadRequest);
        Assert.Equal("O título deve ter até 255 caracteres.", (await FrontendClient.ReadAsync<ErrorResponse>(response)).Error);
    }

    [Fact]
    public async Task Titulo_com_255_caracteres_e_aceito()
    {
        var author = _api.CreateFrontend();
        await author.RegisterAndLoginAsync();

        var response = await author.PostAsync(ApiRoutes.News, new { title = new string('a', 255), text = "Texto" });

        await Expect.StatusAsync(response, HttpStatusCode.Created);
    }

    [Fact]
    public async Task Data_de_nascimento_salva_no_perfil_e_volta_no_login()
    {
        var spa = _api.CreateFrontend();
        var (request, session) = await spa.RegisterAndLoginAsync();

        var response = await spa.PutAsync(ApiRoutes.User(session.User.Id), new
        {
            name = request.Name,
            email = request.Email,
            birthDate = "2001-05-20"
        });

        await Expect.StatusAsync(response, HttpStatusCode.OK);
        Assert.Equal(new DateOnly(2001, 5, 20), (await FrontendClient.ReadAsync<UserView>(response)).BirthDate);
        Assert.Equal(new DateOnly(2001, 5, 20), (await spa.LoginAsync(request.Email, request.Password)).User.BirthDate);
    }

    [Fact]
    public async Task Data_de_nascimento_no_futuro_retorna_400()
    {
        var spa = _api.CreateFrontend();
        var (request, session) = await spa.RegisterAndLoginAsync();

        var response = await spa.PutAsync(ApiRoutes.User(session.User.Id), new
        {
            name = request.Name,
            email = request.Email,
            birthDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(2)).ToString("yyyy-MM-dd")
        });

        await Expect.StatusAsync(response, HttpStatusCode.BadRequest);
        Assert.Equal("A data de nascimento deve estar entre 01/01/1900 e hoje.",
            (await FrontendClient.ReadAsync<ErrorResponse>(response)).Error);
    }

    [Fact]
    public async Task Visualizacao_e_compartilhamento_contam_uma_vez_por_usuario()
    {
        var author = _api.CreateFrontend();
        await author.RegisterAndLoginAsync();
        var news = await CreateNewsAsync(author);
        var reader = _api.CreateFrontend();
        await reader.RegisterAndLoginAsync();

        await Expect.StatusAsync(await author.PostAsync(ApiRoutes.NewsViews(news.Id), new { }), HttpStatusCode.OK);
        await Expect.StatusAsync(await author.PostAsync(ApiRoutes.NewsViews(news.Id), new { }), HttpStatusCode.OK);
        var views = await reader.PostAsync(ApiRoutes.NewsViews(news.Id), new { });
        await reader.PostAsync(ApiRoutes.NewsShares(news.Id), new { });
        var shares = await reader.PostAsync(ApiRoutes.NewsShares(news.Id), new { });

        Assert.Equal(2, await FrontendClient.ReadAsync<int>(views));
        Assert.Equal(1, await FrontendClient.ReadAsync<int>(shares));
        var counters = await FrontendClient.ReadAsync<NewsCountersView>(await reader.GetAsync(ApiRoutes.NewsItem(news.Id)));
        Assert.Equal((2, 1), (counters.Views, counters.Shares));
    }

    [Theory]
    [InlineData("views")]
    [InlineData("shares")]
    public async Task Contador_de_noticia_inexistente_retorna_404(string counter)
    {
        var visitor = _api.CreateFrontend();
        await visitor.RegisterAndLoginAsync();

        var response = await visitor.PostAsync($"{ApiRoutes.NewsItem(Guid.NewGuid())}/{counter}", new { });

        await Expect.StatusAsync(response, HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Respostas_de_outras_pessoas_somam_numa_notificacao_e_a_propria_nao_notifica()
    {
        var author = _api.CreateFrontend();
        var (_, authorSession) = await author.RegisterAndLoginAsync();
        var replier = _api.CreateFrontend();
        await replier.RegisterAndLoginAsync();
        var news = await CreateNewsAsync(author);
        var root = await CommentAsync(author, news.Id);

        await CommentAsync(replier, news.Id, root.Id);
        await CommentAsync(replier, news.Id, root.Id);
        await CommentAsync(author, news.Id, root.Id);

        var notification = Assert.Single(await NotificationsAsync(author, authorSession.User.Id));
        Assert.Equal(("resposta", root.Id, 2, false),
            (notification.Type, notification.CommentId, notification.Quantity, notification.IsRead));
    }

    [Fact]
    public async Task Curtida_de_comentario_notifica_o_autor_mas_nao_quem_curte_o_proprio()
    {
        var author = _api.CreateFrontend();
        var (_, authorSession) = await author.RegisterAndLoginAsync();
        var fan = _api.CreateFrontend();
        await fan.RegisterAndLoginAsync();
        var root = await CommentAsync(author, (await CreateNewsAsync(author)).Id);

        await Expect.StatusAsync(await author.PostAsync(ApiRoutes.CommentLikes, new { commentId = root.Id }), HttpStatusCode.Created);
        await Expect.StatusAsync(await fan.PostAsync(ApiRoutes.CommentLikes, new { commentId = root.Id }), HttpStatusCode.Created);

        var notification = Assert.Single(await NotificationsAsync(author, authorSession.User.Id));
        Assert.Equal(("curtida", root.Id, 1), (notification.Type, notification.CommentId, notification.Quantity));
    }

    [Fact]
    public async Task Marcar_todas_como_lidas_vale_so_para_o_dono()
    {
        var author = _api.CreateFrontend();
        var (_, authorSession) = await author.RegisterAndLoginAsync();
        var replier = _api.CreateFrontend();
        await replier.RegisterAndLoginAsync();
        var news = await CreateNewsAsync(author);
        await CommentAsync(replier, news.Id, (await CommentAsync(author, news.Id)).Id);

        var forbidden = await replier.SendAsync(HttpMethod.Patch, ApiRoutes.ReadAllNotificationsOf(authorSession.User.Id));
        var allowed = await author.SendAsync(HttpMethod.Patch, ApiRoutes.ReadAllNotificationsOf(authorSession.User.Id));

        await Expect.StatusAsync(forbidden, HttpStatusCode.Forbidden);
        await Expect.StatusAsync(allowed, HttpStatusCode.OK);
        Assert.All(await NotificationsAsync(author, authorSession.User.Id), n => Assert.True(n.IsRead));
    }

    [Fact]
    public async Task Contagem_de_curtidas_vem_na_ordem_dos_ids_e_sem_login()
    {
        var author = _api.CreateFrontend();
        await author.RegisterAndLoginAsync();
        var liked = await CreateNewsAsync(author);
        var plain = await CreateNewsAsync(author);
        await Expect.StatusAsync(await author.PostAsync(ApiRoutes.NewsLikes, new { newsId = liked.Id }), HttpStatusCode.Created);

        var response = await _api.CreateFrontend().GetAsync(
            $"{ApiRoutes.LikeCounts}?newsIds={plain.Id}&newsIds={liked.Id}&newsIds={liked.Id}");

        await Expect.StatusAsync(response, HttpStatusCode.OK);
        var counts = await FrontendClient.ReadAsync<LikeCountsView>(response);
        Assert.Equal([0, 1, 1], counts.NewsCounts);
        Assert.Empty(counts.CommentCounts);
    }

    [Fact]
    public async Task Contagem_de_curtidas_com_ids_demais_retorna_400_com_mensagem()
    {
        var query = string.Join("&", Enumerable.Range(0, 151).Select(_ => $"commentIds={Guid.NewGuid()}"));

        var response = await _api.CreateFrontend().GetAsync($"{ApiRoutes.LikeCounts}?{query}");

        await Expect.StatusAsync(response, HttpStatusCode.BadRequest);
        Assert.Equal("Envie no máximo 150 IDs por consulta.", (await FrontendClient.ReadAsync<ErrorResponse>(response)).Error);
    }

    [Fact]
    public async Task Resposta_a_comentario_de_outra_noticia_retorna_400()
    {
        var author = _api.CreateFrontend();
        await author.RegisterAndLoginAsync();
        var root = await CommentAsync(author, (await CreateNewsAsync(author)).Id);
        var otherNews = await CreateNewsAsync(author);

        var response = await author.PostAsync(ApiRoutes.Comments, new { newsId = otherNews.Id, text = "Resposta", parentCommentId = root.Id });

        await Expect.StatusAsync(response, HttpStatusCode.BadRequest);
    }

    [Theory]
    [InlineData(ApiRoutes.NewsLikes, "newsId")]
    [InlineData(ApiRoutes.CommentLikes, "commentId")]
    [InlineData(ApiRoutes.Comments, "newsId")]
    public async Task Curtir_ou_comentar_o_que_nao_existe_retorna_400_e_nao_500(string route, string idField)
    {
        var client = _api.CreateFrontend();
        await client.RegisterAndLoginAsync();
        var body = new Dictionary<string, object> { [idField] = Guid.NewGuid(), ["text"] = "Texto" };

        var response = await client.PostAsync(route, body);

        await Expect.StatusAsync(response, HttpStatusCode.BadRequest);
    }

    [Theory]
    [InlineData("by-news")]
    [InlineData("noticia")]
    public async Task Curtidas_da_noticia_respondem_na_rota_nova_e_na_antiga(string segment)
    {
        var author = _api.CreateFrontend();
        await author.RegisterAndLoginAsync();
        var news = await CreateNewsAsync(author);
        await author.PostAsync(ApiRoutes.NewsLikes, new { newsId = news.Id });

        var response = await author.GetAsync($"{ApiRoutes.NewsLikes}/{segment}/{news.Id}");

        await Expect.StatusAsync(response, HttpStatusCode.OK);
        Assert.Single(await FrontendClient.ReadAsync<List<NewsLikeView>>(response));
    }
}
