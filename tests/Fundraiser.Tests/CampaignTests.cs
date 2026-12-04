using System.Net;
using System.Net.Http.Json;
using Fundraiser.DTOs;
using Fundraiser.Tests.Infrastructure;

namespace Fundraiser.Tests;

// Rule ids (F1, F2, ...) refer to CLEAR_PATH.md section 3.
[Collection(ApiCollection.Name)]
public sealed class CampaignTests(ApiFactory factory)
{
    private readonly HttpClient _anonymous = factory.CreateClient();

    private async Task<(HttpClient Owner, CampaignResponse Campaign)> OwnerWithCampaignAsync()
    {
        var auth = await _anonymous.RegisterNewUserAsync();
        var owner = factory.AuthenticatedClient(auth.Token);
        return (owner, await owner.CreateCampaignAsync());
    }

    private async Task<HttpClient> StrangerAsync()
    {
        var auth = await _anonymous.RegisterNewUserAsync();
        return factory.AuthenticatedClient(auth.Token);
    }

    [Fact]
    public async Task F2_create_without_token_returns_401()
    {
        var response = await _anonymous.PostAsJsonAsync("/api/campaigns", TestApi.NewCampaign());

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task F3_new_campaign_starts_at_zero_and_is_publicly_visible()
    {
        var (_, campaign) = await OwnerWithCampaignAsync();

        var fetched = await _anonymous.GetFromJsonAsync<CampaignResponse>($"/api/campaigns/{campaign.Id}");

        Assert.Equal(0m, fetched!.CurrentAmount);
    }

    [Fact]
    public async Task F1_deadline_in_the_past_returns_400()
    {
        var (owner, _) = await OwnerWithCampaignAsync();
        var request = TestApi.NewCampaign() with { Deadline = DateTime.UtcNow.AddDays(-1) };

        var response = await owner.PostAsJsonAsync("/api/campaigns", request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task F1_title_too_short_returns_400()
    {
        var (owner, _) = await OwnerWithCampaignAsync();
        var request = TestApi.NewCampaign() with { Title = "Hi" };

        var response = await owner.PostAsJsonAsync("/api/campaigns", request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task F4_owner_can_update()
    {
        var (owner, campaign) = await OwnerWithCampaignAsync();
        var update = new UpdateCampaignRequest("Updated title", campaign.Description, campaign.GoalAmount, campaign.Deadline);

        var response = await owner.PutAsJsonAsync($"/api/campaigns/{campaign.Id}", update);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task F4_stranger_update_returns_403()
    {
        var (_, campaign) = await OwnerWithCampaignAsync();
        var stranger = await StrangerAsync();
        var update = new UpdateCampaignRequest("Hijacked title", campaign.Description, campaign.GoalAmount, campaign.Deadline);

        var response = await stranger.PutAsJsonAsync($"/api/campaigns/{campaign.Id}", update);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task F4_stranger_delete_returns_403_and_campaign_survives()
    {
        var (_, campaign) = await OwnerWithCampaignAsync();
        var stranger = await StrangerAsync();

        var response = await stranger.DeleteAsync($"/api/campaigns/{campaign.Id}");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        var stillThere = await _anonymous.GetAsync($"/api/campaigns/{campaign.Id}");
        Assert.Equal(HttpStatusCode.OK, stillThere.StatusCode);
    }

    [Fact]
    public async Task F5_delete_with_donations_returns_409_until_confirmed()
    {
        var (owner, campaign) = await OwnerWithCampaignAsync();
        (await _anonymous.DonateAsync(campaign.Id, 25m)).EnsureSuccessStatusCode();

        var unconfirmed = await owner.DeleteAsync($"/api/campaigns/{campaign.Id}");
        var confirmed = await owner.DeleteAsync($"/api/campaigns/{campaign.Id}?confirm=true");

        Assert.Equal(HttpStatusCode.Conflict, unconfirmed.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, confirmed.StatusCode);
    }

    [Fact]
    public async Task Owner_can_delete_campaign_without_donations()
    {
        var (owner, campaign) = await OwnerWithCampaignAsync();

        var response = await owner.DeleteAsync($"/api/campaigns/{campaign.Id}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var gone = await _anonymous.GetAsync($"/api/campaigns/{campaign.Id}");
        Assert.Equal(HttpStatusCode.NotFound, gone.StatusCode);
    }
}
