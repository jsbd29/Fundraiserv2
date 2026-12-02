namespace Fundraiser.DTOs;

public record DonationResponse
(
     Guid Id,
    Guid CampaignId,
    decimal Amount,
    string DonorDisplayName,
    string? Message,
    DateTime CreatedAt,
    decimal UpdatedCampaignAmount

);
