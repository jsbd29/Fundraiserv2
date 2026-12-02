using System.ComponentModel.DataAnnotations;

namespace Fundraiser.Options;

/// <summary>
/// Strongly-typed view of the "Jwt" section in configuration
/// (appsettings.json + user secrets + environment variables, merged).
///
/// Why a class instead of reading config["Jwt:Secret"] everywhere?
/// - One place defines the keys, so a typo is a compile error, not a null at runtime.
/// - The validation attributes below run once at startup (ValidateOnStart in Program.cs),
///   so a missing/short secret stops the app immediately instead of failing on the
///   first login request.
/// </summary>
public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    // HMAC-SHA256 needs a key of at least 256 bits = 32 bytes, otherwise token
    // creation throws. Enforcing it here gives a clear startup error instead.
    [Required, MinLength(32)]
    public string Secret { get; init; } = string.Empty;

    // "iss" claim: who created the token. The API only accepts tokens it issued itself.
    [Required]
    public string Issuer { get; init; } = string.Empty;

    // "aud" claim: who the token is meant for. Stops a token made for another app being used here.
    [Required]
    public string Audience { get; init; } = string.Empty;

    // How long a login stays valid. After this the client must log in again.
    [Range(1, 24 * 60)]
    public int ExpirationMinutes { get; init; } = 60;
}
