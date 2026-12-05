using System.Net.Http.Headers;
using System.Net.Http.Json;
using Fundraiser.DTOs;

namespace Fundraiser.Tests.Infrastructure;

/// <summary>
/// Small helpers so each test reads like the scenario it checks,
/// not like HTTP plumbing.
/// </summary>
public static class TestApi
{
    // Unique per call, so tests never collide on the unique email/nickname indexes
    // even though they share one database.
    public static string UniqueSuffix() => Guid.NewGuid().ToString("N")[..10];

    public static RegisterRequest NewUser(string password = "Password123!")
    {
        var suffix = UniqueSuffix();
        return new RegisterRequest($"user_{suffix}@example.com", $"user_{suffix}", password);
    }

    public static async Task<AuthResponse> RegisterAsync(this HttpClient client, RegisterRequest request)
    {
        var response = await client.PostAsJsonAsync("/api/users/register", request);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<AuthResponse>())!;
    }

    public static Task<AuthResponse> RegisterNewUserAsync(this HttpClient client) =>
        client.RegisterAsync(NewUser());

    /// <summary>A client that sends "Authorization: Bearer {token}" on every request.</summary>
    public static HttpClient AuthenticatedClient(this ApiFactory factory, string token)
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    public static CreateCampaignRequest NewCampaign(decimal goal = 1_000m) => new(
        Title: "Community garden",
        Description: "Seeds, soil and tools for the neighborhood garden.",
        GoalAmount: goal,
        Deadline: DateTime.UtcNow.AddDays(30));

    public static async Task<CampaignResponse> CreateCampaignAsync(this HttpClient authedClient, decimal goal = 1_000m)
    {
        var response = await authedClient.PostAsJsonAsync("/api/campaigns", NewCampaign(goal));
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<CampaignResponse>())!;
    }

    public static Task<HttpResponseMessage> DonateAsync(
        this HttpClient client, Guid campaignId, decimal amount, string? donorName = null) =>
        client.PostAsJsonAsync(
            $"/api/campaigns/{campaignId}/donations",
            new CreateDonationRequest(amount, donorName, Message: null));
}
