using System.Security.Claims;
using Fundraiser.DTOs;
using Fundraiser.Services;

namespace Fundraiser.Endpoints;

public static class CampaignEndpoints
{
    public static void MapCampaignEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/campaigns")
            .WithTags("Campaigns");

        // Public: Browse all campaigns
        group.MapGet("/", async (ICampaignService campaignService) =>
        {
            var campaigns = await campaignService.GetAllAsync();
            return Results.Ok(campaigns);
        })
        .WithName("GetAllCampaigns")
        .WithSummary("Get all fundraiser campaigns");

        // Public: View single campaign
        group.MapGet("/{id:guid}", async (Guid id, ICampaignService campaignService) =>
        {
            var campaign = await campaignService.GetByIdAsync(id);
            return campaign is null ? Results.NotFound() : Results.Ok(campaign);
        })
        .WithName("GetCampaignById")
        .WithSummary("Get a single fundraiser campaign by ID");

        // Protected: Create a new campaign (requires JWT)
        group.MapPost("/", async (
            CreateCampaignRequest request,
            ClaimsPrincipal principal,
            ICampaignService campaignService) =>
        {
            var userIdClaim = principal.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!Guid.TryParse(userIdClaim, out var ownerId))
            {
                return Results.Unauthorized();
            }

            if (request.Deadline <= DateTime.UtcNow)
            {
                return Results.BadRequest(new { message = "Deadline must be in the future." });
            }

            var created = await campaignService.CreateAsync(request, ownerId);
            return Results.Created($"/api/campaigns/{created.Id}", created);
        })
        .RequireAuthorization()
        .WithName("CreateCampaign")
        .WithSummary("Create a new fundraiser campaign");
    }
}
