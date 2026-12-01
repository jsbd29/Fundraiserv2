using System;
using Fundraiser.DTOs;
using Fundraiser.Services;
using Npgsql.Replication;

namespace Fundraiser.Endpoints;

public static class UserEndpoints
{
    public static async Task MapUserEndpoints (this IEndpointRouteBuilder app)
    { 
        var group = app.MapGroup("/api/users")
            .WithTags("Users");

        group.MapPost("/register", async (RegisterRequest request, IUserServices userService) =>
        {
            var user = await userService.RegisterAsync(request);

            if (user is null)
            {
                return Results.Conflict(new{message = "An account with this email already exists."});
            }
            return Results.Created($"/api/users/{user.Id}", user);

        })
        .WithName("RegisterUser")
        .WithSummary("Register a new user account")
        .Produces<UserResponse>(StatusCodes.Status201Created)
        .Produces(StatusCodes.Status409Conflict)
        .ProducesValidationProblem();
        
     }
}
