using System.Net;
using System.Net.Http.Json;
using Fundraiser.DTOs;
using Fundraiser.Tests.Infrastructure;

namespace Fundraiser.Tests.Integration;

// INTEGRATION tests: real HTTP requests through the whole API (routing, validation,
// auth, services, EF Core, Postgres). Slower than unit tests, but they catch bugs that
// live BETWEEN layers, like a front-end/back-end shape mismatch or a wrong claim name.
//
// The ApiFactory is injected by xUnit because of [Collection(IntegrationCollection.Name)].
[Collection(IntegrationCollection.Name)]
[Trait("Category", "Integration")]
public class AuthTests(ApiFactory api)
{
    private readonly HttpClient _client = api.CreateApiClient();

    // Regression test for bug C1: register used to return a user without a token.
    [Fact]
    public async Task Register_returns_201_with_a_token_and_the_user()
    {
        var nickname = TestApi.UniqueNickname();

        var response = await _client.PostAsJsonAsync("/api/users/register",
            new RegisterRequest($"{nickname}@example.com", nickname, TestApi.Password));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var auth = await response.Content.ReadFromJsonAsync<AuthResponse>();
        Assert.False(string.IsNullOrWhiteSpace(auth!.Token));
        Assert.Equal(nickname, auth.User.Nickname);
    }

    [Fact]
    public async Task Register_never_returns_the_password_hash()
    {
        var nickname = TestApi.UniqueNickname();

        var response = await _client.PostAsJsonAsync("/api/users/register",
            new RegisterRequest($"{nickname}@example.com", nickname, TestApi.Password));

        var rawJson = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain("password", rawJson, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Register_rejects_an_email_that_differs_only_in_case()
    {
        var first = await _client.RegisterAsync();

        var response = await _client.PostAsJsonAsync("/api/users/register",
            new RegisterRequest(first.User.Email.ToUpperInvariant(), TestApi.UniqueNickname(), TestApi.Password));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Register_rejects_a_nickname_that_differs_only_in_case()
    {
        var first = await _client.RegisterAsync();
        var upper = first.User.Nickname.ToUpperInvariant();

        var response = await _client.PostAsJsonAsync("/api/users/register",
            new RegisterRequest($"other_{upper}@example.com", upper, TestApi.Password));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    // [Theory] = one test, run once per [InlineData] row.
    [Theory]
    [InlineData("short")]          // password under 8 characters
    [InlineData("has@sign")]       // used as nickname below: '@' is not allowed
    public async Task Register_returns_400_for_invalid_input(string bad)
    {
        var request = bad.Contains('@')
            ? new RegisterRequest("valid@example.com", bad, TestApi.Password)
            : new RegisterRequest($"{TestApi.UniqueNickname()}@example.com", TestApi.UniqueNickname(), bad);

        var response = await _client.PostAsJsonAsync("/api/users/register", request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Login_works_with_nickname_or_email_in_any_case()
    {
        var user = await _client.RegisterAsync();

        var byNickname = await _client.PostAsJsonAsync("/api/users/login",
            new LoginRequest(user.User.Nickname.ToUpperInvariant(), TestApi.Password));
        var byEmail = await _client.PostAsJsonAsync("/api/users/login",
            new LoginRequest(user.User.Email.ToUpperInvariant(), TestApi.Password));

        Assert.Equal(HttpStatusCode.OK, byNickname.StatusCode);
        Assert.Equal(HttpStatusCode.OK, byEmail.StatusCode);
    }

    // Same 401 for "wrong password" and "no such user", so attackers can't tell which accounts exist.
    [Fact]
    public async Task Login_returns_401_for_wrong_password_and_for_unknown_user()
    {
        var user = await _client.RegisterAsync();

        var wrongPassword = await _client.PostAsJsonAsync("/api/users/login",
            new LoginRequest(user.User.Nickname, "WrongPassword!"));
        var unknownUser = await _client.PostAsJsonAsync("/api/users/login",
            new LoginRequest(TestApi.UniqueNickname(), TestApi.Password));

        Assert.Equal(HttpStatusCode.Unauthorized, wrongPassword.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, unknownUser.StatusCode);
    }

    [Fact]
    public async Task Me_requires_a_token()
    {
        var response = await _client.GetAsync("/api/users/me");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Me_returns_the_logged_in_user()
    {
        var (client, auth) = await api.NewUserAsync();

        var me = await client.GetFromJsonAsync<UserResponse>("/api/users/me");

        Assert.Equal(auth.User.Id, me!.Id);
        Assert.Equal(auth.User.Nickname, me.Nickname);
    }
}
