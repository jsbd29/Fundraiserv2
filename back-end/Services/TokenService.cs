using System.Text;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Fundraiser.Models;
using Fundraiser.Options;

namespace Fundraiser.Services;

// Creates the JWT the client sends back as "Authorization: Bearer <token>".
// IOptions<JwtOptions> is already validated at startup, so no null checks here.
public class TokenService(IOptions<JwtOptions> options) : ITokenService
{
    private readonly JwtOptions _jwt = options.Value;

    public string CreateToken(User user)
    {
        // The same secret is used to SIGN here and to VERIFY in Program.cs (AddJwtBearer).
        // Anyone holding it can forge tokens, which is why it lives in user secrets.
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwt.Secret));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        // Claims = facts about the user stored inside the token. They are signed
        // (can't be changed) but NOT encrypted: anyone can read them at jwt.io,
        // so never put secrets here.
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),   // "sub": who the token is about
            new(JwtRegisteredClaimNames.Email, user.Email),         // "email"
            new("nickname", user.Nickname),                         // custom claim, display form
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()) // unique token id
        };

        var token = new JwtSecurityToken(
            issuer: _jwt.Issuer,
            audience: _jwt.Audience,
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(_jwt.ExpirationMinutes),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
