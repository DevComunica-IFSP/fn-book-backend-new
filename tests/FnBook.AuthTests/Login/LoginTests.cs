using System.Net;
using System.Text.Json;
using FnBook.AuthTests.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace FnBook.AuthTests.Login;

/// <summary>Login: POST /api/Auth/login.</summary>
[Trait("Area", "Login")]
public class LoginTests : IClassFixture<FnBookApiFactory>
{
    private const string GenericError = "Email ou senha inválidos";
    private readonly FnBookApiFactory _api;

    public LoginTests(FnBookApiFactory api) => _api = api;

    private async Task<RegisterRequest> RegisterAsync(FrontendClient frontend)
    {
        var request = TestData.NewUser();
        await Expect.StatusAsync(await frontend.RegisterAsync(request), HttpStatusCode.Created);
        return request;
    }

    [Fact]
    public async Task Login_valido_retorna_200_com_contrato_documentado()
    {
        var frontend = _api.CreateFrontend();
        var user = await RegisterAsync(frontend);

        var response = await frontend.LoginRawAsync(user.Email, user.Password);

        await Expect.StatusAsync(response, HttpStatusCode.OK);
        var raw = await response.Content.ReadAsStringAsync();
        using var json = JsonDocument.Parse(raw);
        var root = json.RootElement;

        // Nomes exatos (camelCase) que o frontend lê.
        Assert.True(root.TryGetProperty("accessToken", out _));
        Assert.True(root.TryGetProperty("tokenType", out _));
        Assert.True(root.TryGetProperty("issuedAtUtc", out _));
        Assert.True(root.TryGetProperty("expiresAtUtc", out _));
        Assert.True(root.TryGetProperty("user", out var userJson));
        Assert.False(userJson.TryGetProperty("password", out _));
        Assert.False(userJson.TryGetProperty("passwordHash", out _));
        Assert.DoesNotContain(user.Password, raw);

        var body = JsonSerializer.Deserialize<LoginResponse>(raw, FrontendClient.Json)!;
        Assert.Equal("Bearer", body.TokenType);
        Assert.Equal(3, body.AccessToken.Split('.').Length);
        Assert.Equal(user.Email, body.User.Email);
        Assert.True(body.User.IsActive);
    }

    [Fact]
    public async Task Validade_informada_corresponde_a_configuracao()
    {
        var frontend = _api.CreateFrontend();
        var user = await RegisterAsync(frontend);

        var session = await frontend.LoginAsync(user.Email, user.Password);

        Assert.Equal(DateTimeKind.Utc, session.ExpiresAtUtc.ToUniversalTime().Kind);
        Assert.Equal(TimeSpan.FromMinutes(FnBookApiFactory.ExpirationMinutes), session.ExpiresAtUtc - session.IssuedAtUtc);
        Assert.InRange(session.IssuedAtUtc, DateTime.UtcNow.AddMinutes(-1), DateTime.UtcNow.AddMinutes(1));
    }

    [Fact]
    public async Task Cada_login_emite_um_token_diferente()
    {
        var frontend = _api.CreateFrontend();
        var user = await RegisterAsync(frontend);

        var first = await frontend.LoginAsync(user.Email, user.Password);
        var second = await frontend.LoginAsync(user.Email, user.Password);

        Assert.NotEqual(first.AccessToken, second.AccessToken);
    }

    [Fact]
    public async Task Senha_errada_retorna_401_com_mensagem_generica()
    {
        var frontend = _api.CreateFrontend();
        var user = await RegisterAsync(frontend);

        var response = await frontend.LoginRawAsync(user.Email, "senha-errada-123");

        await Expect.StatusAsync(response, HttpStatusCode.Unauthorized);
        Assert.Equal(GenericError, (await FrontendClient.ReadAsync<ErrorResponse>(response)).Error);
    }

    [Fact]
    public async Task Email_inexistente_retorna_a_mesma_resposta_que_senha_errada()
    {
        var frontend = _api.CreateFrontend();
        var user = await RegisterAsync(frontend);

        var wrongPassword = await frontend.LoginRawAsync(user.Email, "senha-errada-123");
        var unknownUser = await frontend.LoginRawAsync(TestData.UniqueEmail("ninguem"), "senha-errada-123");

        Assert.Equal(wrongPassword.StatusCode, unknownUser.StatusCode);
        Assert.Equal(
            await wrongPassword.Content.ReadAsStringAsync(),
            await unknownUser.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Usuario_inativo_nao_consegue_logar()
    {
        var frontend = _api.CreateFrontend();
        var user = await RegisterAsync(frontend);
        await _api.WithDbAsync(db => db.Users
            .Where(u => u.Email == user.Email)
            .ExecuteUpdateAsync(s => s.SetProperty(u => u.IsActive, false)));

        var response = await frontend.LoginRawAsync(user.Email, user.Password);

        await Expect.StatusAsync(response, HttpStatusCode.Unauthorized);
        Assert.Equal(GenericError, (await FrontendClient.ReadAsync<ErrorResponse>(response)).Error);
    }

    [Fact]
    public async Task Login_aceita_email_com_maiusculas_diferentes_do_cadastro()
    {
        var frontend = _api.CreateFrontend();
        var user = await RegisterAsync(frontend);

        var response = await frontend.LoginRawAsync(user.Email.ToUpperInvariant(), user.Password);

        await Expect.StatusAsync(response, HttpStatusCode.OK,
            "usuários digitam o e-mail com maiúsculas no celular; e-mail deve ser comparado sem diferenciar caixa.");
    }

    [Fact]
    public async Task Senha_e_sensivel_a_maiusculas()
    {
        var frontend = _api.CreateFrontend();
        var user = await RegisterAsync(frontend);

        var response = await frontend.LoginRawAsync(user.Email, user.Password.ToUpperInvariant());

        await Expect.StatusAsync(response, HttpStatusCode.Unauthorized);
    }

    [Theory]
    [InlineData("", "qualquer-senha")]
    [InlineData("nao-e-email", "qualquer-senha")]
    [InlineData("alguem@fnbook.test", "")]
    public async Task Requisicao_invalida_retorna_400(string email, string password)
    {
        var frontend = _api.CreateFrontend();

        var response = await frontend.LoginRawAsync(email, password);

        await Expect.StatusAsync(response, HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Corpo_vazio_retorna_400()
    {
        var frontend = _api.CreateFrontend();

        var response = await frontend.SendAsync(HttpMethod.Post, ApiRoutes.Login, new { });

        await Expect.StatusAsync(response, HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Login_nao_exige_token_e_ignora_token_invalido()
    {
        var frontend = _api.CreateFrontend();
        var user = await RegisterAsync(frontend);
        frontend.AccessToken = "token-velho-e-invalido";

        var response = await frontend.LoginRawAsync(user.Email, user.Password);

        await Expect.StatusAsync(response, HttpStatusCode.OK,
            "o frontend pode ter um token expirado guardado ao tentar logar de novo.");
    }
}

/// <summary>
/// Proteção contra força bruta. Fica numa classe (e numa API) separada para que um
/// futuro rate limiter não interfira nos outros testes de login.
/// </summary>
[Trait("Area", "Hardening")]
public class LoginBruteForceTests : IClassFixture<FnBookApiFactory>
{
    private readonly FnBookApiFactory _api;

    public LoginBruteForceTests(FnBookApiFactory api) => _api = api;

    [Fact]
    public async Task Tentativas_repetidas_de_senha_errada_sao_bloqueadas()
    {
        var frontend = _api.CreateFrontend();
        var user = TestData.NewUser();
        await Expect.StatusAsync(await frontend.RegisterAsync(user), HttpStatusCode.Created);

        HttpResponseMessage last = null!;
        for (var attempt = 0; attempt < 10; attempt++)
            last = await frontend.LoginRawAsync(user.Email, $"tentativa-{attempt}");

        await Expect.StatusAsync(last, HttpStatusCode.TooManyRequests,
            "sem limite de tentativas (rate limiting / lockout) o login fica exposto a força bruta.");
    }

    [Fact]
    public async Task Conta_bloqueada_recusa_ate_a_senha_certa_e_informa_Retry_After()
    {
        var frontend = _api.CreateFrontend();
        var user = TestData.NewUser();
        await Expect.StatusAsync(await frontend.RegisterAsync(user), HttpStatusCode.Created);
        for (var attempt = 0; attempt < 5; attempt++)
            await frontend.LoginRawAsync(user.Email, $"tentativa-{attempt}");

        var response = await frontend.LoginRawAsync(user.Email, user.Password);

        await Expect.StatusAsync(response, HttpStatusCode.TooManyRequests);
        Assert.NotNull(response.Headers.RetryAfter?.Delta);
        Assert.InRange(response.Headers.RetryAfter!.Delta!.Value, TimeSpan.FromMinutes(1), TimeSpan.FromMinutes(15));
        Assert.False(string.IsNullOrWhiteSpace((await FrontendClient.ReadAsync<ErrorResponse>(response)).Error));
    }

    [Fact]
    public async Task Bloqueio_de_uma_conta_nao_afeta_outra()
    {
        var frontend = _api.CreateFrontend();
        var victim = TestData.NewUser();
        var other = TestData.NewUser();
        await Expect.StatusAsync(await frontend.RegisterAsync(victim), HttpStatusCode.Created);
        await Expect.StatusAsync(await frontend.RegisterAsync(other), HttpStatusCode.Created);
        for (var attempt = 0; attempt < 6; attempt++)
            await frontend.LoginRawAsync(victim.Email, $"tentativa-{attempt}");

        var response = await frontend.LoginRawAsync(other.Email, other.Password);

        await Expect.StatusAsync(response, HttpStatusCode.OK);
    }

    [Fact]
    public async Task Login_certo_zera_a_contagem_de_erros()
    {
        var frontend = _api.CreateFrontend();
        var user = TestData.NewUser();
        await Expect.StatusAsync(await frontend.RegisterAsync(user), HttpStatusCode.Created);

        for (var attempt = 0; attempt < 4; attempt++)
            await frontend.LoginRawAsync(user.Email, $"erro-{attempt}");
        await frontend.LoginAsync(user.Email, user.Password);
        for (var attempt = 0; attempt < 4; attempt++)
            await frontend.LoginRawAsync(user.Email, $"erro-de-novo-{attempt}");

        var response = await frontend.LoginRawAsync(user.Email, "mais-um-erro");

        await Expect.StatusAsync(response, HttpStatusCode.Unauthorized,
            "a contagem deveria ter recomeçado depois do login certo (5ª falha, não 9ª).");
    }
}
