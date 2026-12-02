using Fundraiser.DTOs;

namespace Fundraiser.Services;

public enum CampaignActionResult
{
    Success,
    NotFound,
    Forbidden,
    HasDonationsConflict,
    // Update tried to move the deadline to a past date (only checked when it actually changes).
    InvalidDeadline
}

public interface ICampaignService
{
    Task<CampaignResponse> CreateAsync(CreateCampaignRequest request, Guid ownerId);
    Task<List<CampaignResponse>> GetAllAsync();
    Task<CampaignResponse?> GetByIdAsync(Guid id);
    Task<(CampaignActionResult Result, CampaignResponse? Campaign)> UpdateAsync(
        Guid id, UpdateCampaignRequest request, Guid userId);
    Task<CampaignActionResult> DeleteAsync(Guid id, Guid userId, bool confirmWithDonations = false);
}
