using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Fundraiser.DTOs;
using Fundraiser.Services;

namespace Fundraiser.Endpoints;

public static class UserEndpoints
{
    public static IEndpointRouteBuilder MapUserEndpoints(this IEndpointRouteBuilder app)
    {
        // Every route below starts with /api/users and is grouped under "Users" in Scalar.
        var group = app.MapGroup("/api/users")
            .WithTags("Users");

        // POST /api/users/register  (public)
        // 201 + user on success, 409 if email/nickname taken, 400 if validation fails.
        group.MapPost("/register", async (RegisterRequest request, IUserServices userService) =>
        {
            var user = await userService.RegisterAsync(request);

            if (user is null)
            {
                return Results.Conflict(new { message = "An account with this email or nickname already exists." });
            }

            // 201 Created + a Location header pointing at the new resource.
            return Results.Created($"/api/users/{user.Id}", user);
        })
        .WithName("RegisterUser")
        .WithSummary("Register a new user account")
        .Produces<UserResponse>(StatusCodes.Status201Created)
        .Produces(StatusCodes.Status409Conflict)
        .ProducesValidationProblem();

        // POST /api/users/login  (public)
        // Checks the password; on success returns a JWT the client stores and sends
        // on later requests as "Authorization: Bearer <token>".
        group.MapPost("/login", async (
            LoginRequest request,
            IUserServices userService,
            ITokenService tokenService) =>
        {
            var user = await userService.ValidateCredentialsAsync(request);

            if (user is null)
            {
                // Same 401 for "no such user" and "wrong password", so the response
                // doesn't reveal which accounts exist.
                return Results.Unauthorized();
            }

            var token = tokenService.CreateToken(user);

            // Never return the User entity: it contains PasswordHash.
            return Results.Ok(new AuthResponse(token, UserService.ToResponse(user)));
        })
        .WithName("LoginUser")
        .WithSummary("Authenticate with email or nickname and receive a JWT")
        .Produces<AuthResponse>(StatusCodes.Status200OK) // body is token + user, not just the user
        .Produces(StatusCodes.Status401Unauthorized)
        .ProducesValidationProblem();

        // GET /api/users/me  (requires a valid JWT)
        // RequireAuthorization() makes the auth middleware reject missing/invalid/expired
        // tokens with 401 before this code runs. By the time we're inside, the token's
        // claims are available on ClaimsPrincipal.
        group.MapGet("/me", async (ClaimsPrincipal principal, IUserServices userService) =>
        {
            // "sub" holds the user id we put in the token (TokenService). We read the raw
            // JWT name because MapInboundClaims = false in Program.cs.
            var sub = principal.FindFirstValue(JwtRegisteredClaimNames.Sub);
            if (!Guid.TryParse(sub, out var userId))
            {
                return Results.Unauthorized();
            }

            // Load from the database instead of trusting claims: if the user changed
            // their data (or was deleted) after the token was issued, we return the truth.
            var user = await userService.GetByIdAsync(userId);
            return user is null ? Results.NotFound() : Results.Ok(user);
        })
        .RequireAuthorization()
        .WithName("GetCurrentUser")
        .WithSummary("Get the current authenticated user")
        .Produces<UserResponse>(StatusCodes.Status200OK)
        .Produces(StatusCodes.Status401Unauthorized)
        .Produces(StatusCodes.Status404NotFound);

        return app;
    }
}
