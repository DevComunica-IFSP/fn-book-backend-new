using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using FnBook.AuthTests.Infrastructure;
using Microsoft.IdentityModel.Tokens;

namespace FnBook.AuthTests.Jwt;

/// <summary>Validação do token pela API, usando GET /api/Auth/me como rota protegida.</summary>
[Trait("Area", "JWT")]
public class TokenValidationTests : IClassFixture<FnBookApiFactory>
{
    private readonly FnBookApiFactory _api;

    public TokenValidationTests(FnBookApiFactory api) => _api = api;

    private Task<HttpResponseMessage> MeWithTokenAsync(string? token)
    {
        var frontend = _api.CreateFrontend();
        frontend.AccessToken = token;
        return frontend.GetAsync(ApiRoutes.Me);
    }

    private static void AssertBearerChallenge(HttpResponseMessage response)
    {
        Assert.Contains(response.Headers.WwwAuthenticate, h => h.Scheme == "Bearer");
    }

    [Fact]
    public async Task Token_valido_retorna_a_identidade_do_usuario()
    {
        var frontend = _api.CreateFrontend();
        var (user, session) = await frontend.RegisterAndLoginAsync();

        var response = await frontend.GetAsync(ApiRoutes.Me);

        await Expect.StatusAsync(response, HttpStatusCode.OK);
        var me = await FrontendClient.ReadAsync<MeResponse>(response);
        Assert.Equal(session.User.Id, me.Id);
        Assert.Equal(user.Email, me.Email);
        Assert.Equal(user.Name, me.Name);
        Assert.Equal(user.UserType, me.UserType);
    }

    [Fact]
    public async Task Sem_token_retorna_401_com_desafio_Bearer()
    {
        var response = await MeWithTokenAsync(null);

        await Expect.StatusAsync(response, HttpStatusCode.Unauthorized);
        AssertBearerChallenge(response);
    }

    [Theory]
    [InlineData("abc")]
    [InlineData("a.b.c")]
    [InlineData("eyJhbGciOiJIUzI1NiJ9.e30.")]
    public async Task Token_malformado_retorna_401(string token)
    {
        var response = await MeWithTokenAsync(token);

        await Expect.StatusAsync(response, HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Token_com_payload_adulterado_retorna_401()
    {
        var frontend = _api.CreateFrontend();
        var (_, session) = await frontend.RegisterAndLoginAsync();
        var tampered = TestTokens.TamperPayload(session.AccessToken, p =>
            p["sub"] = JsonSerializer.SerializeToElement(Guid.NewGuid().ToString()));

        var response = await MeWithTokenAsync(tampered);

        await Expect.StatusAsync(response, HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Token_que_tenta_promover_o_perfil_para_admin_retorna_401()
    {
        var frontend = _api.CreateFrontend();
        var (_, session) = await frontend.RegisterAndLoginAsync();
        var tampered = TestTokens.TamperPayload(session.AccessToken, p =>
            p["role"] = JsonSerializer.SerializeToElement("admin"));

        var response = await MeWithTokenAsync(tampered);

        await Expect.StatusAsync(response, HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Token_assinado_com_outra_chave_retorna_401()
    {
        var token = TestTokens.Create(new TestTokens.Spec
        {
            SigningKey = "outra-chave-secreta-com-mais-de-32-bytes-!!"
        });

        var response = await MeWithTokenAsync(token);

        await Expect.StatusAsync(response, HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Token_de_outro_emissor_retorna_401()
    {
        var response = await MeWithTokenAsync(TestTokens.Create(new TestTokens.Spec { Issuer = "https://atacante.example" }));

        await Expect.StatusAsync(response, HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Token_para_outra_audiencia_retorna_401()
    {
        var response = await MeWithTokenAsync(TestTokens.Create(new TestTokens.Spec { Audience = "OutroSistema" }));

        await Expect.StatusAsync(response, HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Token_expirado_retorna_401_com_invalid_token()
    {
        var token = TestTokens.Create(new TestTokens.Spec { Expires = DateTime.UtcNow.AddMinutes(-5) });

        var response = await MeWithTokenAsync(token);

        await Expect.StatusAsync(response, HttpStatusCode.Unauthorized);
        AssertBearerChallenge(response);
        Assert.Contains("invalid_token", response.Headers.WwwAuthenticate.ToString());
    }

    [Fact]
    public async Task Token_expirado_dentro_da_tolerancia_de_30s_ainda_e_aceito()
    {
        var token = TestTokens.Create(new TestTokens.Spec { Expires = DateTime.UtcNow.AddSeconds(-5) });

        var response = await MeWithTokenAsync(token);

        await Expect.StatusAsync(response, HttpStatusCode.OK);
    }

    [Fact]
    public async Task Token_sem_expiracao_retorna_401()
    {
        var token = TestTokens.Create(new TestTokens.Spec
        {
            Expires = null,
            NotBefore = DateTime.UtcNow.AddMinutes(-1)
        });

        var response = await MeWithTokenAsync(token);

        await Expect.StatusAsync(response, HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Token_ainda_nao_valido_nbf_no_futuro_retorna_401()
    {
        var token = TestTokens.Create(new TestTokens.Spec
        {
            NotBefore = DateTime.UtcNow.AddMinutes(10),
            Expires = DateTime.UtcNow.AddMinutes(40)
        });

        var response = await MeWithTokenAsync(token);

        await Expect.StatusAsync(response, HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Token_sem_assinatura_alg_none_retorna_401()
    {
        var response = await MeWithTokenAsync(TestTokens.Unsigned(new TestTokens.Spec()));

        await Expect.StatusAsync(response, HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Token_com_algoritmo_diferente_de_HS256_retorna_401()
    {
        var token = TestTokens.Create(new TestTokens.Spec
        {
            Algorithm = SecurityAlgorithms.HmacSha512,
            SigningKey = FnBookApiFactory.SigningKey + FnBookApiFactory.SigningKey
        });

        var response = await MeWithTokenAsync(token);

        await Expect.StatusAsync(response, HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Token_sem_o_prefixo_Bearer_retorna_401()
    {
        var frontend = _api.CreateFrontend();
        var (_, session) = await frontend.RegisterAndLoginAsync();
        var request = new HttpRequestMessage(HttpMethod.Get, ApiRoutes.Me);
        request.Headers.TryAddWithoutValidation("Authorization", session.AccessToken);

        var response = await frontend.Http.SendAsync(request);

        await Expect.StatusAsync(response, HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Token_na_query_string_nao_e_aceito()
    {
        var frontend = _api.CreateFrontend();
        var (_, session) = await frontend.RegisterAndLoginAsync();
        frontend.AccessToken = null;

        var response = await frontend.GetAsync($"{ApiRoutes.Me}?access_token={session.AccessToken}");

        await Expect.StatusAsync(response, HttpStatusCode.Unauthorized,
            "tokens em URL vazam em logs, histórico e Referer.");
    }

    [Fact]
    public async Task Esquema_Basic_nao_e_aceito()
    {
        var frontend = _api.CreateFrontend();
        var request = new HttpRequestMessage(HttpMethod.Get, ApiRoutes.Me);
        request.Headers.Authorization = new AuthenticationHeaderValue("Basic", "dXNlcjpwYXNz");

        var response = await frontend.Http.SendAsync(request);

        await Expect.StatusAsync(response, HttpStatusCode.Unauthorized);
    }
}
