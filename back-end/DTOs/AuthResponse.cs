using System;

namespace Fundraiser.DTOs;

public record AuthResponse
(
    string Token,
    UserResponse User

);