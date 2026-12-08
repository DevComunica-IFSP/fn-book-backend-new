using System.Net;
using FnBook.AuthTests.Infrastructure;

namespace FnBook.AuthTests.Registration;

/// <summary>
/// Coerência: cadastro, edição de perfil e login aplicam as mesmas regras de e-mail,
/// e o e-mail tem uma única forma canônica (sem espaços nas pontas, minúsculo).
/// </summary>
[Trait("Area", "Cadastro")]
public class ValidationConsistencyTests : IClassFixture<FnBookApiFactory>
{
    private readonly FnBookApiFactory _api;

    public ValidationConsistencyTests(FnBookApiFactory api) => _api = api;

    public static TheoryData<string> InvalidEmails => new()
    {
        "",
        "nao-e-um-email",
        "faltando-dominio@",
        "@sem-usuario.com",
        "com espaco@fnbook.test",
        new string('a', 250) + "@x.com"
    };

    [Theory]
    [MemberData(nameof(InvalidEmails))]
    public async Task Email_invalido_e_recusado_igualmente_no_cadastro_na_edicao_e_no_login(string email)
    {
        var frontend = _api.CreateFrontend();
        var (_, session) = await frontend.RegisterAndLoginAsync();

        var register = await frontend.RegisterAsync(TestData.NewUser(email: email));
        var update = await frontend.PutAsync(ApiRoutes.User(session.User.Id), new { name = "Nome", email });
        var login = await frontend.LoginRawAsync(email, TestData.StrongPassword);

        await Expect.StatusAsync(register, HttpStatusCode.BadRequest, "cadastro");
        await Expect.StatusAsync(update, HttpStatusCode.BadRequest, "edição de perfil");
        await Expect.StatusAsync(login, HttpStatusCode.BadRequest, "login");
    }

    [Fact]
    public async Task Email_e_gravado_e_devolvido_na_forma_canonica()
    {
        var frontend = _api.CreateFrontend();
        var canonical = TestData.UniqueEmail("ana");
        var typed = $"  {canonical.ToUpperInvariant()} ";

        var response = await frontend.RegisterAsync(TestData.NewUser(email: typed.Trim()) with { Email = typed });

        await Expect.StatusAsync(response, HttpStatusCode.Created);
        Assert.Equal(canonical, (await FrontendClient.ReadAsync<UserView>(response)).Email);
        Assert.NotNull(await _api.FindUserByEmailAsync(canonical));
    }

    [Fact]
    public async Task Login_aceita_o_email_com_qualquer_caixa_e_espacos_nas_pontas()
    {
        var frontend = _api.CreateFrontend();
        var user = TestData.NewUser();
        await Expect.StatusAsync(await frontend.RegisterAsync(user), HttpStatusCode.Created);

        var session = await frontend.LoginAsync($" {user.Email.ToUpperInvariant()} ", user.Password);

        Assert.Equal(user.Email, session.User.Email);
    }

    [Fact]
    public async Task Edicao_nao_pode_usar_email_de_outra_conta_mesmo_com_outra_caixa()
    {
        var alice = _api.CreateFrontend();
        var bob = _api.CreateFrontend();
        var (aliceRequest, _) = await alice.RegisterAndLoginAsync();
        var (_, bobSession) = await bob.RegisterAndLoginAsync();

        var response = await bob.PutAsync(ApiRoutes.User(bobSession.User.Id), new
        {
            name = "Bob",
            email = aliceRequest.Email.ToUpperInvariant()
        });

        await Expect.StatusAsync(response, HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Edicao_do_proprio_perfil_pode_manter_o_mesmo_email()
    {
        var alice = _api.CreateFrontend();
        var (request, session) = await alice.RegisterAndLoginAsync();

        var response = await alice.PutAsync(ApiRoutes.User(session.User.Id), new
        {
            name = "Alice Renomeada",
            email = request.Email.ToUpperInvariant()
        });

        await Expect.StatusAsync(response, HttpStatusCode.OK);
        Assert.Equal(request.Email, (await FrontendClient.ReadAsync<UserView>(response)).Email);
    }

    [Theory]
    [InlineData(8, HttpStatusCode.Created)]
    [InlineData(128, HttpStatusCode.Created)]
    [InlineData(129, HttpStatusCode.BadRequest)]
    public async Task Senha_nova_aceita_de_8_a_128_caracteres(int length, HttpStatusCode expected)
    {
        var frontend = _api.CreateFrontend();

        var response = await frontend.RegisterAsync(TestData.NewUser(password: new string('s', length)));

        await Expect.StatusAsync(response, expected);
    }

    [Fact]
    public async Task Nome_maior_que_a_coluna_do_banco_retorna_400()
    {
        var frontend = _api.CreateFrontend();

        var response = await frontend.RegisterAsync(TestData.NewUser(name: new string('n', 201)));

        await Expect.StatusAsync(response, HttpStatusCode.BadRequest);
    }

    private static string PhotoLink(int length)
    {
        const string prefix = "https://fnbook.test/fotos/";
        const string suffix = ".jpg";
        return prefix + new string('f', length - prefix.Length - suffix.Length) + suffix;
    }

    [Theory]
    [InlineData(500, HttpStatusCode.Created)]
    [InlineData(501, HttpStatusCode.BadRequest)]
    public async Task Foto_de_perfil_no_cadastro_e_um_link_de_ate_500_caracteres(int length, HttpStatusCode expected)
    {
        var frontend = _api.CreateFrontend();
        var request = TestData.NewUser() with { ProfilePicture = PhotoLink(length) };

        var response = await frontend.RegisterAsync(request);

        await Expect.StatusAsync(response, expected);
        if (expected == HttpStatusCode.Created)
            Assert.Equal(request.ProfilePicture, (await FrontendClient.ReadAsync<UserView>(response)).ProfilePicture);
    }

    [Fact]
    public async Task Edicao_troca_a_foto_por_outro_link_e_recusa_link_acima_de_500_caracteres()
    {
        var frontend = _api.CreateFrontend();
        var (request, session) = await frontend.RegisterAndLoginAsync();
        var link = PhotoLink(120);

        var valid = await frontend.PutAsync(ApiRoutes.User(session.User.Id), new
        {
            name = request.Name,
            email = request.Email,
            profilePicture = link
        });
        var tooLong = await frontend.PutAsync(ApiRoutes.User(session.User.Id), new
        {
            name = request.Name,
            email = request.Email,
            profilePicture = PhotoLink(501)
        });

        await Expect.StatusAsync(valid, HttpStatusCode.OK);
        await Expect.StatusAsync(tooLong, HttpStatusCode.BadRequest);
        Assert.Equal(link, (await _api.FindUserByEmailAsync(request.Email))!.ProfilePicture);
    }

    [Fact]
    public async Task Foto_enviada_como_imagem_base64_e_recusada_com_400_e_nao_com_erro_do_banco()
    {
        var frontend = _api.CreateFrontend();
        var photo = "data:image/jpeg;base64," + Convert.ToBase64String(new byte[64 * 1024]);

        var response = await frontend.RegisterAsync(TestData.NewUser() with { ProfilePicture = photo });

        await Expect.StatusAsync(response, HttpStatusCode.BadRequest);
        Assert.Contains("profilePicture", await response.Content.ReadAsStringAsync(), StringComparison.OrdinalIgnoreCase);
    }
}
