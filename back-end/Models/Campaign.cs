using System;
using System.Runtime.ConstrainedExecution;

namespace Fundraiser.Models;

public class Campaign
{
    public Guid Id  { get; set; } = Guid.NewGuid();
    public required string  Title { get; set; }
    public required string Description { get; set; }
    public decimal GoalAmount { get; set; }
    public decimal CurrentAmount { get; set; }  = 0m;
    public DateTime Deadline { get; set; }
    public DateTime CreatedAt { get; set; } =DateTime.UtcNow;

    //Foreign key user
    public Guid OwnerId { get; set; }
    public User Owner { get; set; } = null!;

    public ICollection<Donation>Donations { get; set; } =[];

}
