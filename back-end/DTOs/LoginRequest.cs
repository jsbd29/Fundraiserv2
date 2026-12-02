using System.ComponentModel.DataAnnotations;

namespace Fundraiser.DTOs;

// Body of POST /api/users/login.
public record LoginRequest(
    // Either an email or a nickname. 254 covers the longest valid email.
    [Required, MaxLength(254)] string Identifier,

    // Same cap as registration: no valid password is longer, and it stops
    // huge inputs from being hashed.
    [Required, MaxLength(128)] string Password
);
