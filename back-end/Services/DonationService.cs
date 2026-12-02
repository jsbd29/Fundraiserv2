using Microsoft.EntityFrameworkCore;
using Fundraiser.Data;
using Fundraiser.DTOs;
using Fundraiser.Models;

namespace Fundraiser.Services;

public class DonationService(AppDbContext db) : IDonationService
{
    public async Task<(DonationResult Result, DonationResponse? Donation)> CreateAsync(
        Guid campaignId,
        CreateDonationRequest request,
        Guid? donorId)
    {
        var campaign = await db.Campaigns
            .Where(c => c.Id == campaignId)
            .Select(c => new { c.Id, c.Deadline })
            .SingleOrDefaultAsync();

        if (campaign is null)
        {
            return (DonationResult.CampaignNotFound, null);
        }

        if (campaign.Deadline <= DateTime.UtcNow)
        {
            return (DonationResult.CampaignEnded, null);
        }

        // Resolve display name: logged-in nickname > guest input > "Anonymous"
        string displayName;
        if (donorId.HasValue)
        {
            displayName = await db.Users
                .Where(u => u.Id == donorId.Value)
                .Select(u => u.Nickname)
                .SingleOrDefaultAsync() ?? "Anonymous";
        }
        else
        {
            displayName = string.IsNullOrWhiteSpace(request.DonorName)
                ? "Anonymous"
                : request.DonorName.Trim();
        }

        await using var transaction = await db.Database.BeginTransactionAsync();

        var donation = new Donation
        {
            CampaignId = campaignId,
            DonorId = donorId,
            DonorName = displayName,
            Amount = request.Amount,
            Message = string.IsNullOrWhiteSpace(request.Message) ? null : request.Message.Trim()
        };

        db.Donations.Add(donation);
        await db.SaveChangesAsync();

        // Atomically increment CurrentAmount in PostgreSQL to prevent race conditions
        await db.Campaigns
            .Where(c => c.Id == campaignId)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(c => c.CurrentAmount, c => c.CurrentAmount + request.Amount));

        await transaction.CommitAsync();

        var updatedTotal = await db.Campaigns
            .Where(c => c.Id == campaignId)
            .Select(c => c.CurrentAmount)
            .SingleAsync();

        var response = new DonationResponse(
            donation.Id,
            donation.CampaignId,
            donation.Amount,
            displayName,
            donation.Message,
            donation.CreatedAt,
            updatedTotal
        );

        return (DonationResult.Success, response);
    }

    public async Task<List<DonationResponse>?> GetByCampaignIdAsync(Guid campaignId)
    {
        // Without this check an unknown id returns 200 [] which looks like "no donations yet".
        var campaignExists = await db.Campaigns.AnyAsync(c => c.Id == campaignId);
        if (!campaignExists)
        {
            return null;
        }

        return await db.Donations
            .AsNoTracking()
            .Where(d => d.CampaignId == campaignId)
            .OrderByDescending(d => d.CreatedAt)
            .Select(d => new DonationResponse(
                d.Id,
                d.CampaignId,
                d.Amount,
                d.Donor != null ? d.Donor.Nickname : (d.DonorName ?? "Anonymous"),
                d.Message,
                d.CreatedAt,
                d.Campaign.CurrentAmount
            ))
            .ToListAsync();
    }
}
