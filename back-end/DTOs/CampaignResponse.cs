namespace Fundraiser.DTOs;

public record class CampaignResponse
(
    Guid Id,
    string Title,
    string Description,
    decimal GoalAmount,
    decimal CurrentAmount,
    DateTime Deadline,
    DateTime CreatedAt,
    Guid OwnerId,
    string OwnerNickname

);