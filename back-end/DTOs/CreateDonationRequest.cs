using System.ComponentModel.DataAnnotations;

namespace Fundraiser.DTOs;

public record class CreateDonationRequest
(
    [Range(1, 1000000)] decimal Amount,
    [MaxLength(50)] string? DonorName,
    [MaxLength(500)] string? Message

);
