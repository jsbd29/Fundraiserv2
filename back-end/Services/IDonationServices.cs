using System;
using Fundraiser.DTOs;

namespace Fundraiser.Services;

public interface IDonationServices
{
    Task<(DonationResponse? Donation, string? Error)> CreateAsync(
        Guid campaignId,
        CreateDonationRequest request,
        Guid? donorId);

    Task<List<DonationResponse>> GetByCampaignIdAsync(Guid campaignId);

}
