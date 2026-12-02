using System.Security.Claims;
using Fundraiser.DTOs;
using Fundraiser.Services;

namespace Fundraiser.Endpoints;

public static class DonationEndpoints
{
    public static void MapDonationEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/campaigns/{campaignId:guid}/donations")
            .WithTags("Donations");

        // Public: Anyone can donate (logged-in users are automatically linked via JWT if present)
        group.MapPost("/", async (
            Guid campaignId,
            CreateDonationRequest request,
            ClaimsPrincipal principal,
            IDonationServices donationService) =>
        {
            Guid? donorId = null;
            var userIdClaim = principal.FindFirstValue(ClaimTypes.NameIdentifier);
            if (Guid.TryParse(userIdClaim, out var parsedId))
            {
                donorId = parsedId;
            }

            var (donation, error) = await donationService.CreateAsync(campaignId, request, donorId);

            if (error is not null)
            {
                return error == "Campaign not found."
                    ? Results.NotFound(new { message = error })
                    : Results.BadRequest(new { message = error });
            }

            return Results.Created($"/api/campaigns/{campaignId}/donations/{donation!.Id}", donation);
        })
        .WithName("CreateDonation")
        .WithSummary("Donate to a campaign (supports both guest and authenticated users)");

        // Public: View all donations for a campaign
        group.MapGet("/", async (Guid campaignId, IDonationServices donationService) =>
        {
            var donations = await donationService.GetByCampaignIdAsync(campaignId);
            return Results.Ok(donations);
        })
        .WithName("GetCampaignDonations")
        .WithSummary("Get donation history for a specific campaign");
    }
}
