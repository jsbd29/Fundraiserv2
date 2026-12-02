using System;

namespace Fundraiser.Models;

public class Donation
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public decimal Amount { get; set; }
    public string? DonorName { get; set; }
    public string? Message { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    //Reuired foreign Key to campaign
    public Guid CampaignId { get; set; }
    public Campaign Campaign { get; set; } = null!;

    //Optional foreign key to user ( null for guest donnations)
    public Guid? DonorId { get; set; }
    public User? Donor { get; set; }
}
