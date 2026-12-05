using System.Net;
using System.Net.Http.Json;
using Fundraiser.DTOs;
using Fundraiser.Tests.Infrastructure;

namespace Fundraiser.Tests.Integration;

[Collection(IntegrationCollection.Name)]
[Trait("Category", "Integration")]
public class CampaignTests(ApiFactory api)
{
    private readonly HttpClient _guest = api.CreateApiClient();

    // ---------- Create ----------

    [Fact]
    public async Task Create_requires_login()
    {
        var response = await _guest.PostAsJsonAsync("/api/campaigns", TestApi.ValidCampaign());

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Create_rejects_a_past_deadline()
    {
        var (owner, _) = await api.NewUserAsync();

        var response = await owner.PostAsJsonAsync("/api/campaigns",
            TestApi.ValidCampaign(deadline: DateTime.UtcNow.AddDays(-1)));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    // Regression test for bug B5: create used to cap goals at 1,000,000 while update allowed 10,000,000.
    [Theory]
    [InlineData(1)]
    [InlineData(5_000_000)]
    [InlineData(10_000_000)]
    public async Task Create_accepts_goals_within_the_shared_limit(int goal)
    {
        var (owner, _) = await api.NewUserAsync();

        var response = await owner.PostAsJsonAsync("/api/campaigns", TestApi.ValidCampaign(goal));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(10_000_001)]
    public async Task Create_rejects_goals_outside_the_limit(int goal)
    {
        var (owner, _) = await api.NewUserAsync();

        var response = await owner.PostAsJsonAsync("/api/campaigns", TestApi.ValidCampaign(goal));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    // Would have caught the "column c.CreatedAt does not exist" crash: it reads the campaign back
    // through both GET endpoints, which select every column.
    [Fact]
    public async Task Created_campaign_is_listed_and_readable_with_the_owner_nickname()
    {
        var (owner, auth) = await api.NewUserAsync();
        var created = await owner.CreateCampaignAsync();

        var all = await _guest.GetFromJsonAsync<List<CampaignResponse>>("/api/campaigns");
        var one = await _guest.GetFromJsonAsync<CampaignResponse>($"/api/campaigns/{created.Id}");

        Assert.Contains(all!, c => c.Id == created.Id);
        Assert.Equal(auth.User.Nickname, one!.OwnerNickname);
        Assert.Equal(0m, one.CurrentAmount);
    }

    [Fact]
    public async Task Get_unknown_campaign_returns_404()
    {
        var response = await _guest.GetAsync($"/api/campaigns/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    // ---------- Update ----------

    [Fact]
    public async Task Only_the_owner_can_update()
    {
        var (owner, _) = await api.NewUserAsync();
        var (stranger, _) = await api.NewUserAsync();
        var campaign = await owner.CreateCampaignAsync();

        var response = await stranger.PutAsJsonAsync($"/api/campaigns/{campaign.Id}",
            new UpdateCampaignRequest("Hijacked title", campaign.Description, campaign.GoalAmount, campaign.Deadline));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Owner_can_update_title_and_goal()
    {
        var (owner, _) = await api.NewUserAsync();
        var campaign = await owner.CreateCampaignAsync();

        var response = await owner.PutAsJsonAsync($"/api/campaigns/{campaign.Id}",
            new UpdateCampaignRequest("A brand new title", campaign.Description, 2500m, campaign.Deadline));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var updated = await response.Content.ReadFromJsonAsync<CampaignResponse>();
        Assert.Equal("A brand new title", updated!.Title);
        Assert.Equal(2500m, updated.GoalAmount);
    }

    // Regression test for bug B7: an ended campaign's text could never be edited.
    [Fact]
    public async Task Owner_can_edit_an_ended_campaign_without_changing_its_deadline()
    {
        var (owner, auth) = await api.NewUserAsync();
        var endedId = await api.SeedEndedCampaignAsync(auth.User.Id);
        var ended = await owner.GetFromJsonAsync<CampaignResponse>($"/api/campaigns/{endedId}");

        var response = await owner.PutAsJsonAsync($"/api/campaigns/{endedId}",
            new UpdateCampaignRequest("Fixed a typo in the title", ended!.Description, ended.GoalAmount, ended.Deadline));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Update_rejects_moving_the_deadline_into_the_past()
    {
        var (owner, _) = await api.NewUserAsync();
        var campaign = await owner.CreateCampaignAsync();

        var response = await owner.PutAsJsonAsync($"/api/campaigns/{campaign.Id}",
            new UpdateCampaignRequest(campaign.Title, campaign.Description, campaign.GoalAmount, DateTime.UtcNow.AddDays(-2)));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    // ---------- Delete ----------

    [Fact]
    public async Task Only_the_owner_can_delete()
    {
        var (owner, _) = await api.NewUserAsync();
        var (stranger, _) = await api.NewUserAsync();
        var campaign = await owner.CreateCampaignAsync();

        var response = await stranger.DeleteAsync($"/api/campaigns/{campaign.Id}");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Campaign_without_donations_is_deleted_immediately()
    {
        var (owner, _) = await api.NewUserAsync();
        var campaign = await owner.CreateCampaignAsync();

        var response = await owner.DeleteAsync($"/api/campaigns/{campaign.Id}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var after = await _guest.GetAsync($"/api/campaigns/{campaign.Id}");
        Assert.Equal(HttpStatusCode.NotFound, after.StatusCode);
    }

    // The two-step safeguard: 409 first, then delete only with ?confirm=true.
    [Fact]
    public async Task Campaign_with_donations_needs_confirmation_to_delete()
    {
        var (owner, _) = await api.NewUserAsync();
        var campaign = await owner.CreateCampaignAsync();
        (await _guest.DonateAsync(campaign.Id, 10m)).EnsureSuccessStatusCode();

        var withoutConfirm = await owner.DeleteAsync($"/api/campaigns/{campaign.Id}");
        var withConfirm = await owner.DeleteAsync($"/api/campaigns/{campaign.Id}?confirm=true");

        Assert.Equal(HttpStatusCode.Conflict, withoutConfirm.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, withConfirm.StatusCode);
    }
}
