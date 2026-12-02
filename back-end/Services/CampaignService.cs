using System;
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
            Deadline = DateTime.SpecifyKind(request.Deadline, DateTimeKind.Utc),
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

        campaign.Title = request.Title.Trim();
        campaign.Description = request.Description.Trim();
        campaign.GoalAmount = request.GoalAmount;
        campaign.Deadline = DateTime.SpecifyKind(request.Deadline, DateTimeKind.Utc);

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
}
