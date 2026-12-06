using System.Text.Json;
using FnBook.AuthTests.Infrastructure;

namespace FnBook.AuthTests.Jwt;

/// <summary>Conteúdo do token emitido no login (header, claims, tempos).</summary>
[Trait("Area", "JWT")]
public class TokenIssuanceTests : IClassFixture<FnBookApiFactory>
{
    private readonly FnBookApiFactory _api;

    public TokenIssuanceTests(FnBookApiFactory api) => _api = api;

    private async Task<(RegisterRequest User, LoginResponse Session, JsonElement Header, JsonElement Payload)> LoginAsync()
    {
        var frontend = _api.CreateFrontend();
        var (user, session) = await frontend.RegisterAndLoginAsync();
        var (header, payload) = TestTokens.Decode(session.AccessToken);
        return (user, session, header, payload);
    }

    [Fact]
    public async Task Header_usa_HS256_e_tipo_JWT()
    {
        var (_, _, header, _) = await LoginAsync();

        Assert.Equal("HS256", header.GetProperty("alg").GetString());
        Assert.Equal("JWT", header.GetProperty("typ").GetString());
    }

    [Fact]
    public async Task Claims_de_identidade_correspondem_ao_usuario()
    {
        var (user, session, _, payload) = await LoginAsync();

        Assert.Equal(session.User.Id.ToString(), payload.GetProperty("sub").GetString());
        Assert.Equal(user.Email, payload.GetProperty("email").GetString());
        Assert.Equal(user.Name, payload.GetProperty("name").GetString());
        Assert.Equal(user.UserType, payload.GetProperty("role").GetString());
    }

    [Fact]
    public async Task Emissor_e_audiencia_vem_da_configuracao()
    {
        var (_, _, _, payload) = await LoginAsync();

        Assert.Equal(FnBookApiFactory.Issuer, payload.GetProperty("iss").GetString());
        Assert.Equal(FnBookApiFactory.Audience, payload.GetProperty("aud").GetString());
    }

    [Fact]
    public async Task Tempos_iat_nbf_exp_sao_coerentes_com_a_resposta_do_login()
    {
        var (_, session, _, payload) = await LoginAsync();

        var iat = payload.GetProperty("iat").GetInt64();
        var nbf = payload.GetProperty("nbf").GetInt64();
        var exp = payload.GetProperty("exp").GetInt64();

        Assert.Equal(FnBookApiFactory.ExpirationMinutes * 60, exp - iat);
        Assert.True(nbf <= iat + 1);
        Assert.Equal(new DateTimeOffset(session.ExpiresAtUtc).ToUnixTimeSeconds(), exp);
    }

    [Fact]
    public async Task Token_possui_jti_unico()
    {
        var (_, _, _, first) = await LoginAsync();
        var (_, _, _, second) = await LoginAsync();

        var jti1 = first.GetProperty("jti").GetString();
        var jti2 = second.GetProperty("jti").GetString();

        Assert.False(string.IsNullOrWhiteSpace(jti1));
        Assert.NotEqual(jti1, jti2);
    }

    [Fact]
    public async Task Payload_nao_contem_senha_nem_hash()
    {
        var (user, _, _, payload) = await LoginAsync();
        var stored = await _api.FindUserByEmailAsync(user.Email);
        var raw = payload.GetRawText();

        Assert.DoesNotContain(user.Password, raw);
        Assert.DoesNotContain(stored!.PasswordHash, raw);
        Assert.DoesNotContain("password", raw, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Payload_usa_somente_claims_curtas_do_padrao_JWT_sem_duplicatas()
    {
        var (_, _, _, payload) = await LoginAsync();

        var names = payload.EnumerateObject().Select(p => p.Name).ToList();

        // Claims como "http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier"
        // duplicam 'sub'/'email', aumentam o token e criam duas fontes de verdade para o ID.
        Assert.DoesNotContain(names, n => n.StartsWith("http://", StringComparison.OrdinalIgnoreCase));
        Assert.Equal(names.Count, names.Distinct().Count());
        Assert.Equal(JsonValueKind.String, payload.GetProperty("email").ValueKind);
    }
}
