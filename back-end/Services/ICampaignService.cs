using System;
using Fundraiser.DTOs;

namespace Fundraiser.Services;

public interface ICampaignService
{
    Task<CampaignResponse> CreateAsync(CreateCampaignRequest request, Guid ownerId);
    Task<List<CampaignResponse>> GetAllAsync();
    Task<CampaignResponse?> GetByIdAsync(Guid id);
}
