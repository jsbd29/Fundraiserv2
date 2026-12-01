using Fundraiser.DTOs;
using Fundraiser.Services;

namespace Fundraiser.Endpoints;

public static class UserEndpoints
{
    public static IEndpointRouteBuilder MapUserEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/users")
            .WithTags("Users");

        group.MapPost("/register", async (RegisterRequest request, IUserServices userService) =>
        {
            var user = await userService.RegisterAsync(request);

            if (user is null)
            {
                return Results.Conflict(new { message = "An account with this email or nickname already exists." });
            }
            return Results.Created($"/api/users/{user.Id}", user);
        })
        .WithName("RegisterUser")
        .WithSummary("Register a new user account")
        .Produces<UserResponse>(StatusCodes.Status201Created)
        .Produces(StatusCodes.Status409Conflict)
        .ProducesValidationProblem();

        group.MapPost("/login", async (LoginRequest request, IUserServices userService) =>
        {
            var user = await userService.ValidateCredentialsAsync(request);

            if (user is null)
            {
                return Results.Unauthorized();
            }
            // Never return the User entity: it contains PasswordHash
            return Results.Ok(new UserResponse(user.Id, user.Email, user.Nickname, user.CreatedAt));
        })
        .WithName("LoginUser")
        .WithSummary("Log in with email or nickname")
        .Produces<UserResponse>(StatusCodes.Status200OK)
        .Produces(StatusCodes.Status401Unauthorized)
        .ProducesValidationProblem();

        return app;
    }
}
