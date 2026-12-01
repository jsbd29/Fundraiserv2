using System.Security.Claims;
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

        group.MapPost("/login", async (
            LoginRequest request, 
            IUserServices userService,
            ITokenService tokenService) =>
        {
            var user = await userService.ValidateCredentialsAsync(request);

            if (user is null)
            {
                return Results.Unauthorized();
            }
            var token = tokenService.CreateToken(user);
            var userDto = new UserResponse(user.Id, user.Email, user.Nickname, user.CreatedAt);

            // Never return the User entity: it contains PasswordHash
            return Results.Ok(new AuthResponse(token, userDto));
        })
        .WithName("LoginUser")
        .WithSummary("Authenticate with email or nickname and receive a JWT")
        .Produces<UserResponse>(StatusCodes.Status200OK)
        .Produces(StatusCodes.Status401Unauthorized)
        .ProducesValidationProblem();

        group.MapGet("/me", (ClaimsPrincipal principal)=>
        {
            var userId = principal.FindFirstValue(ClaimTypes.NameIdentifier);
            var email = principal.FindFirstValue(ClaimTypes.Email);
            var nickname = principal.FindFirstValue("nickname");

            return Results.Ok(new{ userId, email, nickname});
        })
        .RequireAuthorization()
        .WithName("GetCurrentUser")
        .WithSummary("Get the current authenticated user's claims");

        return app;
    }
}
