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
            .Select(u => u.Nickname) // <-- Fixed: u.Nickname (was uint.Nickname)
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
            .SingleOrDefaultAsync(); // <-- Fixed: SingleOrDefaultAsync (was SingleOrDefault)
    }
}
