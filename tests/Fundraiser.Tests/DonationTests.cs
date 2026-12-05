using System.Net;
using System.Net.Http.Json;
using Fundraiser.DTOs;
using Fundraiser.Tests.Infrastructure;

namespace Fundraiser.Tests;

// Rule ids (D1, D2, ...) refer to CLEAR_PATH.md section 3.
[Collection(ApiCollection.Name)]
public sealed class DonationTests(ApiFactory factory)
{
    private readonly HttpClient _guest = factory.CreateClient();

    private async Task<CampaignResponse> NewCampaignAsync()
    {
        var auth = await _guest.RegisterNewUserAsync();
        return await factory.AuthenticatedClient(auth.Token).CreateCampaignAsync();
    }

    [Fact]
    public async Task D3_D4_guest_donation_without_name_is_anonymous()
    {
        var campaign = await NewCampaignAsync();

        var response = await _guest.DonateAsync(campaign.Id, 10m);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var donation = await response.Content.ReadFromJsonAsync<DonationResponse>();
        Assert.Equal("Anonymous", donation!.DonorDisplayName);
        Assert.Equal(10m, donation.UpdatedCampaignAmount);
    }

    [Fact]
    public async Task D3_D4_signed_in_donor_is_shown_by_nickname()
    {
        var campaign = await NewCampaignAsync();
        var donor = await _guest.RegisterNewUserAsync();

        var response = await factory.AuthenticatedClient(donor.Token).DonateAsync(campaign.Id, 10m, donorName: "Someone Else");

        var donation = await response.Content.ReadFromJsonAsync<DonationResponse>();
        Assert.Equal(donor.User.Nickname, donation!.DonorDisplayName);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public async Task D1_amount_below_minimum_returns_400(int amount)
    {
        var campaign = await NewCampaignAsync();

        var response = await _guest.DonateAsync(campaign.Id, amount);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task D2_donation_to_unknown_campaign_returns_404()
    {
        var response = await _guest.DonateAsync(Guid.NewGuid(), 10m);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    /// <summary>
    /// D5: the total is updated with "CurrentAmount = CurrentAmount + amount" inside the
    /// database, not "read, add in C#, write back". With read-add-write, two requests can
    /// read the same old total and one donation is lost. 50 concurrent $5.00 donations
    /// must add exactly $250.00.
    /// </summary>
    [Fact]
    public async Task D5_fifty_parallel_donations_are_all_counted()
    {
        var campaign = await NewCampaignAsync();
        const int donations = 50;
        const decimal amount = 5.00m;

        var responses = await Task.WhenAll(
            Enumerable.Range(0, donations).Select(_ => factory.CreateClient().DonateAsync(campaign.Id, amount)));

        Assert.All(responses, r => Assert.Equal(HttpStatusCode.Created, r.StatusCode));
        var fetched = await _guest.GetFromJsonAsync<CampaignResponse>($"/api/campaigns/{campaign.Id}");
        Assert.Equal(donations * amount, fetched!.CurrentAmount);

        var history = await _guest.GetFromJsonAsync<List<DonationResponse>>($"/api/campaigns/{campaign.Id}/donations");
        Assert.Equal(donations, history!.Count);
    }
}
