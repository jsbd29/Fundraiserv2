using Fundraiser.DTOs;

namespace Fundraiser.Services;

// Outcome of trying to donate. An enum (instead of an error string) lets the endpoint
// pick the HTTP status with a switch, so rewording a message can't change 404 into 400.
public enum DonationResult
{
    Success,
    CampaignNotFound,
    CampaignEnded
}

public interface IDonationService
{
    Task<(DonationResult Result, DonationResponse? Donation)> CreateAsync(
        Guid campaignId,
        CreateDonationRequest request,
        Guid? donorId);

    // Returns null when the campaign doesn't exist (endpoint turns that into 404),
    // so "no such campaign" is distinguishable from "campaign with zero donations".
    Task<List<DonationResponse>?> GetByCampaignIdAsync(Guid campaignId);
}
