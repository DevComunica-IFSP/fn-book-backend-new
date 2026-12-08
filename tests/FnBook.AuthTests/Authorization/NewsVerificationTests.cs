using System.Net;
using FnBook.AuthTests.Infrastructure;

namespace FnBook.AuthTests.Authorization;

[Trait("Area", "Autorizacao")]
public class NewsVerificationTests : IClassFixture<FnBookApiFactory>
{
    private readonly FnBookApiFactory _api;

    public NewsVerificationTests(FnBookApiFactory api) => _api = api;

    private static object ForgedVerification(string title, Guid verifiedBy) => new
    {
        title,
        text = "Texto da notícia.",
        finalTruth = true,
        isVerified = true,
        verifiedBy,
        verificationDate = DateTime.UtcNow
    };

    private static async Task<NewsVerificationView> ReadNewsAsync(HttpResponseMessage response) =>
        await FrontendClient.ReadAsync<NewsVerificationView>(response);

    [Fact]
    public async Task Autor_nao_marca_a_propria_noticia_como_verificada_no_cadastro()
    {
        var author = _api.CreateFrontend();
        var (_, session) = await author.RegisterAndLoginAsync();

        var response = await author.PostAsync(ApiRoutes.News, ForgedVerification("Forjada", session.User.Id));

        await Expect.StatusAsync(response, HttpStatusCode.Created);
        var news = await ReadNewsAsync(response);
        Assert.False(news.IsVerified);
        Assert.Null(news.FinalTruth);
        Assert.Null(news.VerifiedBy);
        Assert.Null(news.VerificationDate);
    }

    [Fact]
    public async Task Autor_nao_marca_a_propria_noticia_como_verificada_na_edicao()
    {
        var author = _api.CreateFrontend();
        var (_, session) = await author.RegisterAndLoginAsync();
        var created = await ReadNewsAsync(await author.PostAsync(ApiRoutes.News, TestData.NewNews()));

        var response = await author.PutAsync(ApiRoutes.NewsItem(created.Id), ForgedVerification("Editada", session.User.Id));

        await Expect.StatusAsync(response, HttpStatusCode.OK);
        Assert.False((await ReadNewsAsync(response)).IsVerified);
    }

    [Fact]
    public async Task Usuario_comum_nao_usa_a_rota_de_verificacao_nem_na_propria_noticia()
    {
        var author = _api.CreateFrontend();
        await author.RegisterAndLoginAsync();
        var created = await ReadNewsAsync(await author.PostAsync(ApiRoutes.News, TestData.NewNews()));

        var response = await author.PutAsync(ApiRoutes.NewsVerification(created.Id), new { finalTruth = true });

        await Expect.StatusAsync(response, HttpStatusCode.Forbidden);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Admin_verifica_e_o_servidor_registra_quem_e_quando(bool finalTruth)
    {
        var (admin, adminSession) = await _api.CreateAdminAsync();
        var author = _api.CreateFrontend();
        await author.RegisterAndLoginAsync();
        var created = await ReadNewsAsync(await author.PostAsync(ApiRoutes.News, TestData.NewNews()));
        var before = DateTime.UtcNow.AddSeconds(-5);

        var response = await admin.PutAsync(ApiRoutes.NewsVerification(created.Id), new
        {
            finalTruth,
            verifiedBy = Guid.NewGuid(),
            verificationDate = new DateTime(2000, 1, 1)
        });

        await Expect.StatusAsync(response, HttpStatusCode.OK);
        var news = await ReadNewsAsync(response);
        Assert.True(news.IsVerified);
        Assert.Equal(finalTruth, news.FinalTruth);
        Assert.Equal(adminSession.User.Id, news.VerifiedBy);
        Assert.True(news.VerificationDate >= before, "a data da verificação é definida pelo servidor");
    }

    [Fact]
    public async Task Verificacao_sem_o_veredito_retorna_400()
    {
        var (admin, _) = await _api.CreateAdminAsync();
        var created = await ReadNewsAsync(await admin.PostAsync(ApiRoutes.News, TestData.NewNews()));

        var response = await admin.PutAsync(ApiRoutes.NewsVerification(created.Id), new { });

        await Expect.StatusAsync(response, HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Verificacao_de_noticia_inexistente_retorna_404()
    {
        var (admin, _) = await _api.CreateAdminAsync();

        var response = await admin.PutAsync(ApiRoutes.NewsVerification(Guid.NewGuid()), new { finalTruth = false });

        await Expect.StatusAsync(response, HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Autor_que_muda_o_texto_depois_da_verificacao_perde_o_selo()
    {
        var (admin, _) = await _api.CreateAdminAsync();
        var author = _api.CreateFrontend();
        await author.RegisterAndLoginAsync();
        var created = await ReadNewsAsync(await author.PostAsync(ApiRoutes.News, TestData.NewNews()));
        await Expect.StatusAsync(
            await admin.PutAsync(ApiRoutes.NewsVerification(created.Id), new { finalTruth = true }), HttpStatusCode.OK);

        var response = await author.PutAsync(ApiRoutes.NewsItem(created.Id), new
        {
            title = created.Title,
            text = "Texto trocado depois que o admin conferiu."
        });

        await Expect.StatusAsync(response, HttpStatusCode.OK);
        var news = await ReadNewsAsync(response);
        Assert.False(news.IsVerified);
        Assert.Null(news.FinalTruth);
        Assert.Null(news.VerifiedBy);
    }

    [Fact]
    public async Task Edicao_que_nao_muda_titulo_nem_texto_mantem_o_selo()
    {
        var (admin, _) = await _api.CreateAdminAsync();
        var author = _api.CreateFrontend();
        await author.RegisterAndLoginAsync();
        var created = await ReadNewsAsync(await author.PostAsync(ApiRoutes.News, TestData.NewNews()));
        await admin.PutAsync(ApiRoutes.NewsVerification(created.Id), new { finalTruth = false });

        var response = await author.PutAsync(ApiRoutes.NewsItem(created.Id), new
        {
            title = created.Title,
            text = created.Text,
            image = "https://example.com/capa.jpg"
        });

        await Expect.StatusAsync(response, HttpStatusCode.OK);
        var news = await ReadNewsAsync(response);
        Assert.True(news.IsVerified);
        Assert.Equal(false, news.FinalTruth);
    }
}
