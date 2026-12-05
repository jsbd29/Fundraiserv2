using System.Net;
using System.Net.Http.Json;
using Fundraiser.DTOs;
using Fundraiser.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace Fundraiser.Tests.Integration;

[Collection(IntegrationCollection.Name)]
[Trait("Category", "Integration")]
public class DonationTests(ApiFactory api)
{
    private readonly HttpClient _guest = api.CreateApiClient();

    // Regression test for bug B1, the most important one: logged-in donations were saved as guests.
    // Checks BOTH what the API returns AND what is stored in the database.
    [Fact]
    public async Task Logged_in_donation_is_linked_to_the_donor()
    {
        var (owner, _) = await api.NewUserAsync();
        var campaign = await owner.CreateCampaignAsync();
        var (donor, donorAuth) = await api.NewUserAsync();

        var response = await donor.DonateAsync(campaign.Id, 25m);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var donation = await response.Content.ReadFromJsonAsync<DonationResponse>();
        Assert.Equal(donorAuth.User.Nickname, donation!.DonorDisplayName);

        await using var scope = api.CreateDbScope(out var db);
        var stored = await db.Donations.AsNoTracking().SingleAsync(d => d.Id == donation.Id);
        Assert.Equal(donorAuth.User.Id, stored.DonorId);
    }

    [Fact]
    public async Task Guest_donation_uses_the_given_name_or_Anonymous()
    {
        var (owner, _) = await api.NewUserAsync();
        var campaign = await owner.CreateCampaignAsync();

        var named = await _guest.DonateAsync(campaign.Id, 10m, donorName: "  Maria  ");
        var anonymous = await _guest.DonateAsync(campaign.Id, 10m);

        Assert.Equal("Maria", (await named.Content.ReadFromJsonAsync<DonationResponse>())!.DonorDisplayName);
        Assert.Equal("Anonymous", (await anonymous.Content.ReadFromJsonAsync<DonationResponse>())!.DonorDisplayName);
    }

    [Fact]
    public async Task Donations_add_up_on_the_campaign()
    {
        var (owner, _) = await api.NewUserAsync();
        var campaign = await owner.CreateCampaignAsync();

        (await _guest.DonateAsync(campaign.Id, 10.50m)).EnsureSuccessStatusCode();
        (await _guest.DonateAsync(campaign.Id, 4.50m)).EnsureSuccessStatusCode();

        var after = await _guest.GetFromJsonAsync<CampaignResponse>($"/api/campaigns/{campaign.Id}");
        Assert.Equal(15m, after!.CurrentAmount);
    }

    // Many donations at the SAME time. If the total were updated as "read, add, write back",
    // two requests could read the same old total and one donation would be lost.
    // DonationService uses ExecuteUpdateAsync (SET CurrentAmount = CurrentAmount + x in SQL),
    // so the database does the addition atomically and the total must be exact.
    [Fact]
    public async Task Simultaneous_donations_are_all_counted()
    {
        var (owner, _) = await api.NewUserAsync();
        var campaign = await owner.CreateCampaignAsync();

        var requests = Enumerable.Range(0, 20).Select(_ => _guest.DonateAsync(campaign.Id, 5m));
        var responses = await Task.WhenAll(requests);

        Assert.All(responses, r => Assert.Equal(HttpStatusCode.Created, r.StatusCode));
        var after = await _guest.GetFromJsonAsync<CampaignResponse>($"/api/campaigns/{campaign.Id}");
        Assert.Equal(100m, after!.CurrentAmount);
    }

    [Fact]
    public async Task Donating_to_an_unknown_campaign_returns_404()
    {
        var response = await _guest.DonateAsync(Guid.NewGuid(), 10m);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Donating_to_an_ended_campaign_returns_400()
    {
        var (_, owner) = await api.NewUserAsync();
        var endedId = await api.SeedEndedCampaignAsync(owner.User.Id);

        var response = await _guest.DonateAsync(endedId, 10m);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    [InlineData(1_000_001)]
    public async Task Donation_amount_must_be_within_limits(int amount)
    {
        var (owner, _) = await api.NewUserAsync();
        var campaign = await owner.CreateCampaignAsync();

        var response = await _guest.DonateAsync(campaign.Id, amount);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Donation_list_shows_newest_first()
    {
        var (owner, _) = await api.NewUserAsync();
        var campaign = await owner.CreateCampaignAsync();
        (await _guest.DonateAsync(campaign.Id, 1m, donorName: "First")).EnsureSuccessStatusCode();
        (await _guest.DonateAsync(campaign.Id, 2m, donorName: "Second")).EnsureSuccessStatusCode();

        var list = await _guest.GetFromJsonAsync<List<DonationResponse>>($"/api/campaigns/{campaign.Id}/donations");

        Assert.Equal(new[] { "Second", "First" }, list!.Select(d => d.DonorDisplayName));
    }

    [Fact]
    public async Task Donation_list_for_unknown_campaign_returns_404()
    {
        var response = await _guest.GetAsync($"/api/campaigns/{Guid.NewGuid()}/donations");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
