using System;
using Fundraiser.DTOs;
using Fundraiser.Models;


namespace Fundraiser.Services;

public interface IUserServices
{
    Task<UserResponse?> RegisterAsync(RegisterRequest request);
    Task<User?> ValidateCredentialsAsync(LoginRequest request);

}
