using System;

namespace Fundraiser.DTOs;

public record UserResponse
(
        Guid Id, 
        string Email, 
        string Nickname,
        DateTime CreatedAt
        
);

/*

Why Separate DTOs from Models/User.cs?

• Security: Prevents over-posting attacks (e.g., a user trying to pass a custom Id or CreatedAt in the JSON body) and ensures PasswordHash is never serialized in HTTP responses.
• Clean OpenAPI Docs: Scalar will automatically display only email and password in the request body example, and id, email, and createdAt in the 201 Created response schema.



*/