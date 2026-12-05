using System.Net;
using System.Net.Http.Json;
using Fundraiser.DTOs;
using Fundraiser.Tests.Infrastructure;

namespace Fundraiser.Tests;

// Rule ids (A1, A2, ...) refer to CLEAR_PATH.md section 3.
[Collection(ApiCollection.Name)]
public sealed class AuthTests(ApiFactory factory)
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task Register_returns_201_with_token_and_never_the_password_hash()
    {
        var response = await _client.PostAsJsonAsync("/api/users/register", TestApi.NewUser());

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("\"token\"", body);
        Assert.DoesNotContain("passwordHash", body, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task A1_register_with_same_email_in_different_case_returns_409()
    {
        var first = TestApi.NewUser();
        await _client.RegisterAsync(first);

        var duplicate = first with { Email = first.Email.ToUpperInvariant(), Nickname = $"other_{TestApi.UniqueSuffix()}" };
        var response = await _client.PostAsJsonAsync("/api/users/register", duplicate);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task A2_register_with_same_nickname_in_different_case_returns_409()
    {
        var first = TestApi.NewUser();
        await _client.RegisterAsync(first);

        var duplicate = first with { Email = $"other_{TestApi.UniqueSuffix()}@example.com", Nickname = first.Nickname.ToUpperInvariant() };
        var response = await _client.PostAsJsonAsync("/api/users/register", duplicate);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task A3_register_with_short_password_returns_400()
    {
        var response = await _client.PostAsJsonAsync("/api/users/register", TestApi.NewUser(password: "short"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Theory]
    [InlineData("email")]
    [InlineData("nickname")]
    public async Task A4_login_with_email_or_nickname_returns_token(string identifierKind)
    {
        var user = TestApi.NewUser();
        await _client.RegisterAsync(user);
        var identifier = identifierKind == "email" ? user.Email : user.Nickname;

        var response = await _client.PostAsJsonAsync("/api/users/login", new LoginRequest(identifier, user.Password));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var auth = await response.Content.ReadFromJsonAsync<AuthResponse>();
        Assert.False(string.IsNullOrWhiteSpace(auth!.Token));
    }

    [Fact]
    public async Task Login_with_wrong_password_returns_401()
    {
        var user = TestApi.NewUser();
        await _client.RegisterAsync(user);

        var response = await _client.PostAsJsonAsync("/api/users/login", new LoginRequest(user.Email, "WrongPassword1!"));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    // The 2023 capstone built SQL by string concatenation, so this input logged in as anyone.
    // EF Core sends parameters, so the quote is just part of a string that matches nothing.
    [Theory]
    [InlineData("' OR '1'='1")]
    [InlineData("admin'--")]
    public async Task Login_with_sql_injection_input_returns_401(string attack)
    {
        await _client.RegisterNewUserAsync();

        var response = await _client.PostAsJsonAsync("/api/users/login", new LoginRequest(attack, attack));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task A5_me_without_token_returns_401()
    {
        var response = await _client.GetAsync("/api/users/me");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task A5_me_with_forged_token_returns_401()
    {
        var forged = factory.AuthenticatedClient("eyJhbGciOiJIUzI1NiJ9.eyJzdWIiOiIxIn0.invalid-signature");

        var response = await forged.GetAsync("/api/users/me");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task A5_me_with_valid_token_returns_the_caller()
    {
        var auth = await _client.RegisterNewUserAsync();
        var client = factory.AuthenticatedClient(auth.Token);

        var me = await client.GetFromJsonAsync<UserResponse>("/api/users/me");

        Assert.Equal(auth.User.Id, me!.Id);
    }
}
