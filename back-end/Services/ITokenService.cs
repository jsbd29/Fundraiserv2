using System;
using Fundraiser.Models;

namespace Fundraiser.Services;

public interface ITokenService
{
    string CreateToken(User user);

}
