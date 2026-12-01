using System;
using System.ComponentModel.DataAnnotations;

namespace Fundraiser.DTOs;

public record RegisterRequest(

    [Required, EmailAddress] string Email,
    [Required, MinLength(3), MaxLength(20), RegularExpression("^[a-zA-Z0-9_]+$")] string Nickname,
    [Required, MinLength(8)] string Password

    );

