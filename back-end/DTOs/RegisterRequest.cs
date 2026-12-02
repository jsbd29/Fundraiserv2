using System.ComponentModel.DataAnnotations;

namespace Fundraiser.DTOs;

// Body of POST /api/users/register.
// The attributes are checked automatically by builder.Services.AddValidation()
// before the endpoint runs; invalid input gets a 400 ValidationProblem response.
public record RegisterRequest(

    // 254 = the maximum length of an email address (RFC 5321).
    [Required, EmailAddress, MaxLength(254)] string Email,

    // Letters, digits and underscore only. Crucially no '@', which is how login
    // tells a nickname apart from an email (see UserService.ValidateCredentialsAsync).
    [Required, MinLength(3), MaxLength(20), RegularExpression("^[a-zA-Z0-9_]+$")] string Nickname,

    // MaxLength protects the server: hashing is deliberately slow, so without a cap
    // someone could send megabyte-sized passwords to burn CPU.
    [Required, MinLength(8), MaxLength(128)] string Password
);
