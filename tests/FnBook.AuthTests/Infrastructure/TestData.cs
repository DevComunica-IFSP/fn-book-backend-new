using System.Net;

namespace FnBook.AuthTests.Infrastructure;

public static class TestData
{
    public const string StrongPassword = "Senha-Forte#2026";

    public static string UniqueEmail(string prefix = "user") =>
        $"{prefix}.{Guid.NewGuid():N}@fnbook.test";

    public static RegisterRequest NewUser(
        string? email = null,
        string password = StrongPassword,
        string name = "Usuário de Teste",
        string userType = "usuario") =>
        new(name, email ?? UniqueEmail(), password, userType);

    public static object NewNews(string title = "Notícia de teste", Guid? createdBy = null) => new
    {
        title,
        text = "Conteúdo da notícia usada nos testes de autenticação.",
        createdBy
    };

    public static object NewComment(Guid newsId, string text = "Comentário de teste", Guid? userId = null) => new
    {
        newsId,
        text,
        userId
    };
}

/// <summary>Asserções com mensagem útil (mostra o corpo da resposta quando falha).</summary>
public static class Expect
{
    public static async Task StatusAsync(HttpResponseMessage response, HttpStatusCode expected, string? because = null)
    {
        if (response.StatusCode == expected)
            return;

        var body = response.Content is null ? "" : await response.Content.ReadAsStringAsync();
        Assert.Fail(
            $"Esperado HTTP {(int)expected} {expected}, recebido {(int)response.StatusCode} {response.StatusCode} " +
            $"em {response.RequestMessage?.Method} {response.RequestMessage?.RequestUri?.PathAndQuery}." +
            (because is null ? "" : $"\nMotivo: {because}") +
            $"\nCorpo: {Truncate(body)}");
    }

    public static async Task StatusInAsync(HttpResponseMessage response, string because, params HttpStatusCode[] expected)
    {
        if (expected.Contains(response.StatusCode))
            return;

        var body = response.Content is null ? "" : await response.Content.ReadAsStringAsync();
        Assert.Fail(
            $"Esperado um de [{string.Join(", ", expected.Select(s => (int)s))}], recebido {(int)response.StatusCode} " +
            $"em {response.RequestMessage?.Method} {response.RequestMessage?.RequestUri?.PathAndQuery}." +
            $"\nMotivo: {because}\nCorpo: {Truncate(body)}");
    }

    private static string Truncate(string value) => value.Length <= 600 ? value : value[..600] + "…";
}
