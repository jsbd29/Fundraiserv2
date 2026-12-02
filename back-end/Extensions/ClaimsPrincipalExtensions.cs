using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

namespace Fundraiser.Extensions;

// One place that knows how to read "who is calling?" from the JWT.
// Before this, four endpoints each did FindFirstValue(...) + Guid.TryParse(...), and one
// of them used the wrong claim name (ClaimTypes.NameIdentifier) so it silently got null.
public static class ClaimsPrincipalExtensions
{
    // Returns the user's id from the "sub" claim, or null for guests / malformed tokens.
    // We read the raw JWT name "sub" because Program.cs sets MapInboundClaims = false,
    // which means ASP.NET does NOT rename "sub" to ClaimTypes.NameIdentifier.
    public static Guid? GetUserId(this ClaimsPrincipal principal)
    {
        var sub = principal.FindFirstValue(JwtRegisteredClaimNames.Sub);
        return Guid.TryParse(sub, out var id) ? id : null;
    }
}
