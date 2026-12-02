using Microsoft.EntityFrameworkCore;
using Fundraiser.Data;
using Fundraiser.DTOs;
using Fundraiser.Models;

namespace Fundraiser.Services;

public class CampaignService(AppDbContext db) : ICampaignService
{
    public async Task<CampaignResponse> CreateAsync(CreateCampaignRequest request, Guid ownerId)
    {
        var campaign = new Campaign
        {
            Title = request.Title.Trim(),
            Description = request.Description.Trim(),
            GoalAmount = request.GoalAmount,
            Deadline = ToUtc(request.Deadline),
            OwnerId = ownerId
        };

        db.Campaigns.Add(campaign);
        await db.SaveChangesAsync();

        var ownerNickname = await db.Users
            .Where(u => u.Id == ownerId)
            .Select(u => u.Nickname)
            .SingleAsync();

        return new CampaignResponse(
            campaign.Id,
            campaign.Title,
            campaign.Description,
            campaign.GoalAmount,
            campaign.CurrentAmount,
            campaign.Deadline,
            campaign.CreatedAt,
            campaign.OwnerId,
            ownerNickname
        );
    }

    public async Task<List<CampaignResponse>> GetAllAsync()
    {
        return await db.Campaigns
            .AsNoTracking()
            .OrderByDescending(c => c.CreatedAt)
            .Select(c => new CampaignResponse(
                c.Id,
                c.Title,
                c.Description,
                c.GoalAmount,
                c.CurrentAmount,
                c.Deadline,
                c.CreatedAt,
                c.OwnerId,
                c.Owner.Nickname
            ))
            .ToListAsync();
    }

    public async Task<CampaignResponse?> GetByIdAsync(Guid id)
    {
        return await db.Campaigns
            .AsNoTracking()
            .Where(c => c.Id == id)
            .Select(c => new CampaignResponse(
                c.Id,
                c.Title,
                c.Description,
                c.GoalAmount,
                c.CurrentAmount,
                c.Deadline,
                c.CreatedAt,
                c.OwnerId,
                c.Owner.Nickname
            ))
            .SingleOrDefaultAsync();
    }

    public async Task<(CampaignActionResult Result, CampaignResponse? Campaign)> UpdateAsync(
        Guid id, UpdateCampaignRequest request, Guid userId)
    {
        var campaign = await db.Campaigns
            .Include(c => c.Owner)
            .SingleOrDefaultAsync(c => c.Id == id);

        if (campaign is null)
            return (CampaignActionResult.NotFound, null);

        if (campaign.OwnerId != userId)
            return (CampaignActionResult.Forbidden, null);

        // Only validate the deadline if the owner actually changed it. Otherwise an owner
        // could never fix a typo in the title once the campaign had ended, because the
        // (unchanged) deadline would already be in the past.
        var newDeadline = ToUtc(request.Deadline);
        if (newDeadline != campaign.Deadline && newDeadline <= DateTime.UtcNow)
            return (CampaignActionResult.InvalidDeadline, null);

        campaign.Title = request.Title.Trim();
        campaign.Description = request.Description.Trim();
        campaign.GoalAmount = request.GoalAmount;
        campaign.Deadline = newDeadline;

        await db.SaveChangesAsync();

        var response = new CampaignResponse(
            campaign.Id,
            campaign.Title,
            campaign.Description,
            campaign.GoalAmount,
            campaign.CurrentAmount,
            campaign.Deadline,
            campaign.CreatedAt,
            campaign.OwnerId,
            campaign.Owner.Nickname
        );

        return (CampaignActionResult.Success, response);
    }

    public async Task<CampaignActionResult> DeleteAsync(
        Guid id, Guid userId, bool confirmWithDonations = false)
    {
        var campaign = await db.Campaigns
            .Where(c => c.Id == id)
            .Select(c => new { c.Id, c.OwnerId, c.CurrentAmount })
            .SingleOrDefaultAsync();

        if (campaign is null)
            return CampaignActionResult.NotFound;

        if (campaign.OwnerId != userId)
            return CampaignActionResult.Forbidden;

        if (campaign.CurrentAmount > 0 && !confirmWithDonations)
            return CampaignActionResult.HasDonationsConflict;

        await db.Campaigns.Where(c => c.Id == id).ExecuteDeleteAsync();
        return CampaignActionResult.Success;
    }

    // Converts any incoming DateTime to real UTC.
    // SpecifyKind(..., Utc) only RELABELS the value without shifting the clock: if the JSON
    // was "2026-12-31T10:00:00+02:00", ASP.NET parses it as LOCAL time (Kind=Local), and just
    // relabelling it as UTC would store the wrong instant. ToUniversalTime() actually converts.
    // Values with Kind=Unspecified (no offset in the JSON) are treated as already UTC.
    // (Postgres "timestamp with time zone" columns require Kind=Utc via Npgsql.)
    private static DateTime ToUtc(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.ToUniversalTime(),
        _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
    };
}
