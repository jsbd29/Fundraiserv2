using System.Text;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Fundraiser.Models;
using Microsoft.IdentityModel.Tokens;
using Microsoft.EntityFrameworkCore.Metadata.Internal;


namespace Fundraiser.Services;

public class TokenService(IConfiguration config) : ITokenService
{
    public string  CreateToken(User user)
{
    var secret = config["Jwt:secret"]
    ?? throw new InvalidCastException("JWT Secret is missing!");
    
    var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret));

    var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
    
    var claims = new List<Claim>
    {
        new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
        new(JwtRegisteredClaimNames.Email, user.Email),
        new("nickname", user.Nickname),
        new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
    };

    var expires = DateTime.UtcNow.AddMinutes(
        double.Parse(config["Jwt:ExpirationMinutes"] ?? "60"));

    var token = new JwtSecurityToken(
        issuer: config["Jwt:Issuer"],
        audience: config["Jwt:Audience"],
        claims:claims,
        expires: expires,
        signingCredentials: credentials
    );
    return new JwtSecurityTokenHandler().WriteToken(token);
}

}
