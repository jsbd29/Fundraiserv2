using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Fundraiser.DTOs;
using Fundraiser.Extensions;
using Fundraiser.Services;

namespace Fundraiser.Endpoints;

public static class CampaignEndpoints
{
    public static void MapCampaignEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/campaigns")
            .WithTags("Campaigns");

        // 1. Public: Browse all campaigns
        group.MapGet("/", async (ICampaignService campaignService) =>
        {
            var campaigns = await campaignService.GetAllAsync();
            return Results.Ok(campaigns);
        })
        .WithName("GetAllCampaigns")
        .WithSummary("Get all fundraiser campaigns");

        // 2. Public: View single campaign
        group.MapGet("/{id:guid}", async (Guid id, ICampaignService campaignService) =>
        {
            var campaign = await campaignService.GetByIdAsync(id);
            return campaign is null ? Results.NotFound() : Results.Ok(campaign);
        })
        .WithName("GetCampaignById")
        .WithSummary("Get a single fundraiser campaign by ID");

        // 3. Protected: Create a new campaign
        group.MapPost("/", async (
            CreateCampaignRequest request,
            ClaimsPrincipal principal,
            ICampaignService campaignService) =>
        {
            if (principal.GetUserId() is not Guid ownerId)
            {
                return Results.Unauthorized();
            }

            // ToUniversalTime() so a "+02:00" offset in the JSON is compared correctly.
            if (request.Deadline.ToUniversalTime() <= DateTime.UtcNow)
            {
                return Results.BadRequest(new { message = "Deadline must be in the future." });
            }

            var created = await campaignService.CreateAsync(request, ownerId);
            return Results.Created($"/api/campaigns/{created.Id}", created);
        })
        .RequireAuthorization()
        .WithName("CreateCampaign")
        .WithSummary("Create a new fundraiser campaign");

        // 4. Protected: Owner-only Update
        group.MapPut("/{id:guid}", async (
            Guid id,
            UpdateCampaignRequest request,
            ClaimsPrincipal principal,
            ICampaignService campaignService) =>
        {
            if (principal.GetUserId() is not Guid userId)
            {
                return Results.Unauthorized();
            }

            // The "deadline must be in the future" rule lives in the service for updates,
            // because it only applies when the deadline actually changes (see UpdateAsync).
            var (result, updated) = await campaignService.UpdateAsync(id, request, userId);

            return result switch
            {
                CampaignActionResult.NotFound => Results.NotFound(),
                CampaignActionResult.Forbidden => Results.Forbid(),
                CampaignActionResult.InvalidDeadline =>
                    Results.BadRequest(new { message = "Deadline must be in the future." }),
                _ => Results.Ok(updated)
            };
        })
        .RequireAuthorization()
        .WithName("UpdateCampaign")
        .WithSummary("Update an existing campaign (owner only)");

        // 5. Protected: Owner-only Delete with Donation Safeguard
        group.MapDelete("/{id:guid}", async (
            Guid id,
            ClaimsPrincipal principal,
            ICampaignService campaignService,
            // "= false" makes ?confirm optional. Without a default, minimal APIs treat a
            // non-nullable bool as REQUIRED and answer a plain DELETE with 400.
            // (C# requires optional parameters to come last.)
            [FromQuery] bool confirm = false) =>
        {
            if (principal.GetUserId() is not Guid userId)
            {
                return Results.Unauthorized();
            }

            var result = await campaignService.DeleteAsync(id, userId, confirm);

            return result switch
            {
                CampaignActionResult.NotFound => Results.NotFound(),
                CampaignActionResult.Forbidden => Results.Forbid(),
                CampaignActionResult.HasDonationsConflict => Results.Conflict(new
                {
                    requiresConfirmation = true,
                    message = "Warning: This campaign already has donations. Re-send with ?confirm=true to permanently delete."
                }),
                _ => Results.NoContent()
            };
        })
        .RequireAuthorization()
        .WithName("DeleteCampaign")
        .WithSummary("Delete a campaign (owner only; warns if donations exist)");
    }
}
