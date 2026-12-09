using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace FnBook.AuthTests.Infrastructure;

public sealed class FrontendClient
{
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public HttpClient Http { get; }
    public string? AccessToken { get; set; }
    public string Origin { get; set; } = FnBookApiFactory.FrontendOrigin;

    public FrontendClient(HttpClient http) => Http = http;

    public Task<HttpResponseMessage> RegisterAsync(RegisterRequest request) =>
        SendAsync(HttpMethod.Post, ApiRoutes.Users, request);

    public Task<HttpResponseMessage> LoginRawAsync(string email, string password) =>
        SendAsync(HttpMethod.Post, ApiRoutes.Login, new LoginRequest(email, password));

    public async Task<LoginResponse> LoginAsync(string email, string password)
    {
        var response = await LoginRawAsync(email, password);
        await Expect.StatusAsync(response, HttpStatusCode.OK);
        var body = await ReadAsync<LoginResponse>(response);
        AccessToken = body.AccessToken;
        return body;
    }

    public async Task<(RegisterRequest Request, LoginResponse Session)> RegisterAndLoginAsync(string? userType = null)
    {
        var request = TestData.NewUser(userType: userType ?? "usuario");
        var response = await RegisterAsync(request);
        await Expect.StatusAsync(response, HttpStatusCode.Created);
        var session = await LoginAsync(request.Email, request.Password);
        return (request, session);
    }

    public void Logout() => AccessToken = null;

    public Task<HttpResponseMessage> GetAsync(string url) => SendAsync(HttpMethod.Get, url);
    public Task<HttpResponseMessage> PostAsync(string url, object body) => SendAsync(HttpMethod.Post, url, body);
    public Task<HttpResponseMessage> PutAsync(string url, object body) => SendAsync(HttpMethod.Put, url, body);
    public Task<HttpResponseMessage> DeleteAsync(string url) => SendAsync(HttpMethod.Delete, url);

    public Task<HttpResponseMessage> SendAsync(HttpMethod method, string url, object? body = null)
    {
        var request = new HttpRequestMessage(method, url);

        if (!string.IsNullOrEmpty(Origin))
            request.Headers.TryAddWithoutValidation("Origin", Origin);

        if (!string.IsNullOrEmpty(AccessToken))
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", AccessToken);

        if (body is not null)
            request.Content = JsonContent.Create(body, body.GetType(), options: Json);

        return Http.SendAsync(request);
    }

    public static async Task<T> ReadAsync<T>(HttpResponseMessage response)
    {
        var value = await response.Content.ReadFromJsonAsync<T>(Json);
        Assert.NotNull(value);
        return value!;
    }
}
