namespace Fundraiser.DTOs;

// Shared validation limits for Create and Update. Before this, Create allowed up to
// 1,000,000 and Update up to 10,000,000, so a goal could be raised past what creating allowed.
// Attributes need compile-time constants, which is why these are `const`.
public static class CampaignLimits
{
    public const double MinGoal = 1;
    public const double MaxGoal = 10_000_000;
}
