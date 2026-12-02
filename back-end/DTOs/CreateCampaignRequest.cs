using System;
using System.ComponentModel.DataAnnotations;

namespace Fundraiser.DTOs;

public record CreateCampaignRequest
(
    [Required, MinLength(5), MaxLength(120)] string Title,
    [Required, MinLength(20), MaxLength(2000)] string Description,
    [Range(CampaignLimits.MinGoal, CampaignLimits.MaxGoal)] decimal GoalAmount,
    [Required ] DateTime Deadline

);
