using Fundraiser.DTOs;
using Fundraiser.Models;

namespace Fundraiser.Services;

public interface IUserService
{
    // Returns the created user entity (so the endpoint can issue a JWT for it),
    // or null if the email/nickname is already taken.
    Task<User?> RegisterAsync(RegisterRequest request);

    // Returns the user if identifier + password match, otherwise null.
    Task<User?> ValidateCredentialsAsync(LoginRequest request);

    // Returns the user's public data, or null if no user has this id.
    Task<UserResponse?> GetByIdAsync(Guid id);
}
