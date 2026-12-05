using System.Net.Http.Headers;
using System.Net.Http.Json;
using Fundraiser.DTOs;
using Fundraiser.Models;

namespace Fundraiser.Tests.Infrastructure;

// Small helpers so each test reads like the scenario it checks:
// "register a user, create a campaign, donate" instead of 20 lines of HTTP plumbing.
public static class TestApi
{
    public const string Password = "Password123!";

    // Every test makes its OWN users and campaigns with unique names, so tests never
    // depend on each other and can run in parallel against the same database.
    public static string UniqueNickname() => "u" + Guid.NewGuid().ToString("N")[..12];

    public static async Task<AuthResponse> RegisterAsync(this HttpClient client, string? nickname = null)
    {
        nickname ??= UniqueNickname();
        var response = await client.PostAsJsonAsync("/api/users/register",
            new RegisterRequest($"{nickname}@example.com", nickname, Password));
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<AuthResponse>())!;
    }

    // A client that sends "Authorization: Bearer <token>" on every request, like the React app.
    public static HttpClient AuthenticatedClient(this ApiFactory api, string token)
    {
        var client = api.CreateApiClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    // Registers a fresh user and returns a client logged in as them.
    public static async Task<(HttpClient Client, AuthResponse Auth)> NewUserAsync(this ApiFactory api)
    {
        var auth = await api.CreateApiClient().RegisterAsync();
        return (api.AuthenticatedClient(auth.Token), auth);
    }

    public static CreateCampaignRequest ValidCampaign(decimal goal = 1000m, DateTime? deadline = null) =>
        new(
            Title: "Community garden tools",
            Description: "Buying shared tools for the neighbourhood garden this spring.",
            GoalAmount: goal,
            Deadline: deadline ?? DateTime.UtcNow.AddDays(30));

    public static async Task<CampaignResponse> CreateCampaignAsync(this HttpClient client, decimal goal = 1000m)
    {
        var response = await client.PostAsJsonAsync("/api/campaigns", ValidCampaign(goal));
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<CampaignResponse>())!;
    }

    public static Task<HttpResponseMessage> DonateAsync(
        this HttpClient client, Guid campaignId, decimal amount, string? donorName = null, string? message = null) =>
        client.PostAsJsonAsync($"/api/campaigns/{campaignId}/donations",
            new CreateDonationRequest(amount, donorName, message));

    // The API refuses to create a campaign with a past deadline, so to test "ended campaign"
    // behavior we insert one straight into the database.
    public static async Task<Guid> SeedEndedCampaignAsync(this ApiFactory api, Guid ownerId)
    {
        await using var scope = api.CreateDbScope(out var db);
        var campaign = new Campaign
        {
            Title = "Finished campaign",
            Description = "This campaign already reached its deadline yesterday.",
            GoalAmount = 500m,
            Deadline = DateTime.UtcNow.AddDays(-1),
            OwnerId = ownerId,
        };
        db.Campaigns.Add(campaign);
        await db.SaveChangesAsync();
        return campaign.Id;
    }
}
