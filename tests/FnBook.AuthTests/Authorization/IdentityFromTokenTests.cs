using System.Net;
using FnBook.AuthTests.Infrastructure;

namespace FnBook.AuthTests.Authorization;

/// <summary>
/// O autor de um recurso deve vir do token (claim "sub"), nunca do corpo da requisição.
/// Caso contrário, qualquer usuário logado publica "em nome" de outro.
/// </summary>
[Trait("Area", "Autorizacao")]
public class IdentityFromTokenTests : IClassFixture<FnBookApiFactory>
{
    private readonly FnBookApiFactory _api;

    public IdentityFromTokenTests(FnBookApiFactory api) => _api = api;

    private static async Task<NewsView> CreateNewsAsync(FrontendClient author)
    {
        var response = await author.PostAsync(ApiRoutes.News, TestData.NewNews());
        await Expect.StatusAsync(response, HttpStatusCode.Created);
        return await FrontendClient.ReadAsync<NewsView>(response);
    }

    [Fact]
    public async Task Comentario_e_atribuido_ao_usuario_do_token()
    {
        var alice = _api.CreateFrontend();
        var (_, aliceSession) = await alice.RegisterAndLoginAsync();
        var news = await CreateNewsAsync(alice);

        var response = await alice.PostAsync(ApiRoutes.Comments, TestData.NewComment(news.Id));

        await Expect.StatusAsync(response, HttpStatusCode.Created);
        var comment = await FrontendClient.ReadAsync<CommentView>(response);
        Assert.Equal(aliceSession.User.Id, comment.UserId);
    }

    [Fact]
    public async Task Comentario_ignora_userId_de_outra_pessoa_enviado_no_corpo()
    {
        var alice = _api.CreateFrontend();
        var bob = _api.CreateFrontend();
        var (_, aliceSession) = await alice.RegisterAndLoginAsync();
        var (_, bobSession) = await bob.RegisterAndLoginAsync();
        var news = await CreateNewsAsync(alice);

        var response = await bob.PostAsync(ApiRoutes.Comments, TestData.NewComment(news.Id, userId: aliceSession.User.Id));

        await Expect.StatusAsync(response, HttpStatusCode.Created);
        var comment = await FrontendClient.ReadAsync<CommentView>(response);
        Assert.Equal(bobSession.User.Id, comment.UserId);
    }

    [Fact]
    public async Task Noticia_criada_registra_o_usuario_do_token_como_autor()
    {
        var alice = _api.CreateFrontend();
        var (_, aliceSession) = await alice.RegisterAndLoginAsync();

        var news = await CreateNewsAsync(alice);

        Assert.True(aliceSession.User.Id == news.CreatedBy,
            $"createdBy deveria ser o usuário autenticado ({aliceSession.User.Id}), mas foi '{news.CreatedBy?.ToString() ?? "null"}'.");
    }

    [Fact]
    public async Task Noticia_ignora_createdBy_de_outra_pessoa_enviado_no_corpo()
    {
        var alice = _api.CreateFrontend();
        var bob = _api.CreateFrontend();
        var (_, aliceSession) = await alice.RegisterAndLoginAsync();
        var (_, bobSession) = await bob.RegisterAndLoginAsync();

        var response = await bob.PostAsync(ApiRoutes.News, TestData.NewNews(createdBy: aliceSession.User.Id));

        await Expect.StatusAsync(response, HttpStatusCode.Created);
        var news = await FrontendClient.ReadAsync<NewsView>(response);
        Assert.True(bobSession.User.Id == news.CreatedBy,
            $"Bob publicou uma notícia em nome de Alice: createdBy={news.CreatedBy}.");
    }

    [Fact]
    public async Task Edicao_de_comentario_nao_troca_o_autor()
    {
        var alice = _api.CreateFrontend();
        var (_, aliceSession) = await alice.RegisterAndLoginAsync();
        var news = await CreateNewsAsync(alice);
        var created = await FrontendClient.ReadAsync<CommentView>(
            await alice.PostAsync(ApiRoutes.Comments, TestData.NewComment(news.Id)));

        var response = await alice.PutAsync(ApiRoutes.Comment(created.Id), new
        {
            userId = Guid.NewGuid(),
            newsId = news.Id,
            text = "texto editado"
        });

        await Expect.StatusAsync(response, HttpStatusCode.OK);
        var updated = await FrontendClient.ReadAsync<CommentView>(response);
        Assert.Equal("texto editado", updated.Text);
        Assert.True(aliceSession.User.Id == updated.UserId,
            $"A edição trocou o autor do comentário para {updated.UserId}.");
    }

    [Fact]
    public async Task Curtida_e_registrada_para_o_usuario_do_token()
    {
        var alice = _api.CreateFrontend();
        var bob = _api.CreateFrontend();
        var (_, aliceSession) = await alice.RegisterAndLoginAsync();
        var (_, bobSession) = await bob.RegisterAndLoginAsync();
        var news = await CreateNewsAsync(alice);

        var response = await bob.PostAsync(ApiRoutes.NewsLikes, new { userId = aliceSession.User.Id, newsId = news.Id });

        if (response.StatusCode == HttpStatusCode.Created)
        {
            var like = await FrontendClient.ReadAsync<NewsLikeView>(response);
            Assert.True(bobSession.User.Id == like.UserId,
                $"Bob registrou uma curtida em nome de Alice (userId={like.UserId}).");
        }
        else
        {
            await Expect.StatusAsync(response, HttpStatusCode.Forbidden);
        }
    }
}
