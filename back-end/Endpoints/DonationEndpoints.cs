using System.Security.Claims;
using Fundraiser.DTOs;
using Fundraiser.Extensions;
using Fundraiser.Services;

namespace Fundraiser.Endpoints;

public static class DonationEndpoints
{
    public static void MapDonationEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/campaigns/{campaignId:guid}/donations")
            .WithTags("Donations");

        // Public: anyone can donate. No RequireAuthorization() here, but the auth middleware
        // still reads a Bearer token if one is sent, so logged-in users are linked to their
        // donation via the "sub" claim. Guests simply have no claims (donorId stays null).
        group.MapPost("/", async (
            Guid campaignId,
            CreateDonationRequest request,
            ClaimsPrincipal principal,
            IDonationService donationService) =>
        {
            var donorId = principal.GetUserId();

            var (result, donation) = await donationService.CreateAsync(campaignId, request, donorId);

            return result switch
            {
                DonationResult.CampaignNotFound => Results.NotFound(new { message = "Campaign not found." }),
                DonationResult.CampaignEnded => Results.BadRequest(new
                {
                    message = "This campaign has ended and is no longer accepting donations."
                }),
                _ => Results.Created($"/api/campaigns/{campaignId}/donations/{donation!.Id}", donation)
            };
        })
        .WithName("CreateDonation")
        .WithSummary("Donate to a campaign (supports both guest and authenticated users)")
        .Produces<DonationResponse>(StatusCodes.Status201Created)
        .Produces(StatusCodes.Status400BadRequest)
        .Produces(StatusCodes.Status404NotFound)
        .ProducesValidationProblem();

        // Public: view all donations for a campaign (404 if the campaign doesn't exist).
        group.MapGet("/", async (Guid campaignId, IDonationService donationService) =>
        {
            var donations = await donationService.GetByCampaignIdAsync(campaignId);
            return donations is null ? Results.NotFound() : Results.Ok(donations);
        })
        .WithName("GetCampaignDonations")
        .WithSummary("Get donation history for a specific campaign")
        .Produces<List<DonationResponse>>(StatusCodes.Status200OK)
        .Produces(StatusCodes.Status404NotFound);
    }
}
