using Fundraiser.Models;

namespace Fundraiser.Services;

public interface ITokenService
{
    // Builds a signed JWT for a user who has already proven their password.
    string CreateToken(User user);
}
