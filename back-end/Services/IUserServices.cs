using System;
using Fundraiser.DTOs;


namespace Fundraiser.Services;

public interface IUserServices
{
    Task<UserResponse?> RegisterAsync(RegisterRequest request);

}
