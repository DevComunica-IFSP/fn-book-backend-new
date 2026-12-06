using System.Net;
using System.Text.Json;
using FnBook.AuthTests.Infrastructure;

namespace FnBook.AuthTests.Registration;

/// <summary>Cadastro de usuário: POST /api/Users (anônimo).</summary>
[Trait("Area", "Cadastro")]
public class RegistrationTests : IClassFixture<FnBookApiFactory>
{
    private readonly FnBookApiFactory _api;

    public RegistrationTests(FnBookApiFactory api) => _api = api;

    [Fact]
    public async Task Cadastro_valido_retorna_201_com_Location_e_usuario_ativo()
    {
        var frontend = _api.CreateFrontend();
        var request = TestData.NewUser();

        var response = await frontend.RegisterAsync(request);

        await Expect.StatusAsync(response, HttpStatusCode.Created);
        Assert.NotNull(response.Headers.Location);

        var user = await FrontendClient.ReadAsync<UserView>(response);
        Assert.NotEqual(Guid.Empty, user.Id);
        Assert.Equal(request.Email, user.Email);
        Assert.Equal(request.Name, user.Name);
        Assert.True(user.IsActive);
        Assert.EndsWith(user.Id.ToString(), response.Headers.Location!.ToString(), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Resposta_do_cadastro_nao_expoe_senha_nem_hash()
    {
        var frontend = _api.CreateFrontend();
        var request = TestData.NewUser();

        var response = await frontend.RegisterAsync(request);
        await Expect.StatusAsync(response, HttpStatusCode.Created);

        var raw = await response.Content.ReadAsStringAsync();
        using var json = JsonDocument.Parse(raw);
        var keys = json.RootElement.EnumerateObject().Select(p => p.Name.ToLowerInvariant()).ToList();

        Assert.DoesNotContain("password", keys);
        Assert.DoesNotContain("passwordhash", keys);
        Assert.DoesNotContain(request.Password, raw);
    }

    [Fact]
    public async Task Senha_e_armazenada_com_hash_Identity_V3_e_nunca_em_texto_puro()
    {
        var frontend = _api.CreateFrontend();
        var request = TestData.NewUser();
        await Expect.StatusAsync(await frontend.RegisterAsync(request), HttpStatusCode.Created);

        var stored = await _api.FindUserByEmailAsync(request.Email);

        Assert.NotNull(stored);
        Assert.NotEqual(request.Password, stored!.PasswordHash);
        Assert.DoesNotContain(request.Password, stored.PasswordHash);
        var bytes = Convert.FromBase64String(stored.PasswordHash);
        Assert.Equal(0x01, bytes[0]); // marcador de formato do Identity V3 (PBKDF2)
    }

    [Fact]
    public async Task Usuario_recem_cadastrado_consegue_fazer_login()
    {
        var frontend = _api.CreateFrontend();
        var request = TestData.NewUser();
        await Expect.StatusAsync(await frontend.RegisterAsync(request), HttpStatusCode.Created);

        var session = await frontend.LoginAsync(request.Email, request.Password);

        Assert.Equal(request.Email, session.User.Email);
    }

    [Fact]
    public async Task Email_ja_cadastrado_retorna_400_com_mensagem_de_erro()
    {
        var frontend = _api.CreateFrontend();
        var request = TestData.NewUser();
        await Expect.StatusAsync(await frontend.RegisterAsync(request), HttpStatusCode.Created);

        var duplicate = await frontend.RegisterAsync(request with { Name = "Outro Nome" });

        await Expect.StatusAsync(duplicate, HttpStatusCode.BadRequest);
        var error = await FrontendClient.ReadAsync<ErrorResponse>(duplicate);
        Assert.False(string.IsNullOrWhiteSpace(error.Error));
    }

    [Fact]
    public async Task Email_ja_cadastrado_com_maiusculas_diferentes_tambem_e_recusado()
    {
        var frontend = _api.CreateFrontend();
        var request = TestData.NewUser();
        await Expect.StatusAsync(await frontend.RegisterAsync(request), HttpStatusCode.Created);

        var duplicate = await frontend.RegisterAsync(request with { Email = request.Email.ToUpperInvariant() });

        await Expect.StatusAsync(duplicate, HttpStatusCode.BadRequest,
            "e-mails são case-insensitive: 'Ana@x.com' e 'ana@x.com' são a mesma conta.");
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Senha_vazia_ou_em_branco_retorna_400(string password)
    {
        var frontend = _api.CreateFrontend();

        var response = await frontend.RegisterAsync(TestData.NewUser(password: password));

        await Expect.StatusAsync(response, HttpStatusCode.BadRequest);
    }

    [Theory]
    [InlineData("1")]
    [InlineData("123")]
    [InlineData("abc12")]
    public async Task Senha_fraca_com_menos_de_8_caracteres_retorna_400(string password)
    {
        var frontend = _api.CreateFrontend();

        var response = await frontend.RegisterAsync(TestData.NewUser(password: password));

        await Expect.StatusAsync(response, HttpStatusCode.BadRequest,
            "a API não deve aceitar senhas triviais (mínimo recomendado: 8 caracteres).");
    }

    [Theory]
    [InlineData("")]
    [InlineData("nao-e-um-email")]
    [InlineData("faltando-dominio@")]
    public async Task Email_invalido_retorna_400(string email)
    {
        var frontend = _api.CreateFrontend();

        var response = await frontend.RegisterAsync(TestData.NewUser(email: email));

        await Expect.StatusAsync(response, HttpStatusCode.BadRequest,
            "um e-mail inválido impede o login depois (LoginRequestDto exige [EmailAddress]).");
    }

    [Fact]
    public async Task Nome_vazio_retorna_400()
    {
        var frontend = _api.CreateFrontend();

        var response = await frontend.RegisterAsync(TestData.NewUser(name: ""));

        await Expect.StatusAsync(response, HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Cadastro_publico_nao_permite_escolher_perfil_privilegiado()
    {
        var frontend = _api.CreateFrontend();
        var request = TestData.NewUser(userType: "admin");

        var response = await frontend.RegisterAsync(request);

        if (response.StatusCode == HttpStatusCode.Created)
        {
            var user = await FrontendClient.ReadAsync<UserView>(response);
            Assert.False(
                string.Equals(user.UserType, "admin", StringComparison.OrdinalIgnoreCase),
                "Escalada de privilégio: o cadastro anônimo aceitou userType='admin' vindo do cliente. " +
                "O perfil deve ser definido pelo servidor (ex.: 'usuario').");
        }
        else
        {
            await Expect.StatusAsync(response, HttpStatusCode.BadRequest);
        }
    }

    [Fact]
    public async Task Cadastro_nao_exige_token()
    {
        var frontend = _api.CreateFrontend();
        frontend.AccessToken = null;

        var response = await frontend.RegisterAsync(TestData.NewUser());

        Assert.NotEqual(HttpStatusCode.Unauthorized, response.StatusCode);
        await Expect.StatusAsync(response, HttpStatusCode.Created);
    }
}
