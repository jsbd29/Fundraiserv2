using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using Fundraiser.Data;
using Fundraiser.DTOs;
using Fundraiser.Models;

namespace Fundraiser.Services;

public class UserService(
    AppDbContext db,
    IPasswordHasher<User> passwordHasher) : IUserService
{
    // A real hash of a throwaway password, computed once when the app starts.
    // Used when login can't find the user, so we still spend the same time hashing
    // (see ValidateCredentialsAsync for why).
    private static readonly User DummyUser =
        new() { Email = "", Nickname = "", NormalizedNickname = "", PasswordHash = "" };
    private static readonly string DummyPasswordHash =
        new PasswordHasher<User>().HashPassword(DummyUser, Guid.NewGuid().ToString());

    public async Task<User?> RegisterAsync(RegisterRequest request)
    {
        // Normalize: trim spaces and lowercase, so lookups are case-insensitive.
        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        var displayNickname = request.Nickname.Trim();
        var normalizedNickname = displayNickname.ToLowerInvariant();

        // Fast, friendly check: is the email or nickname already used?
        // Compares against NormalizedNickname so "Bob" is blocked if "bob" exists.
        var taken = await db.Users.AnyAsync(u =>
            u.Email == normalizedEmail || u.NormalizedNickname == normalizedNickname);
        if (taken)
        {
            return null; // endpoint turns this into 409 Conflict
        }

        // Build the entity. PasswordHash starts empty because the hasher's API
        // takes the user object as a parameter; we fill it on the next line.
        var user = new User
        {
            Email = normalizedEmail,
            Nickname = displayNickname,
            NormalizedNickname = normalizedNickname,
            PasswordHash = string.Empty
        };
        user.PasswordHash = passwordHasher.HashPassword(user, request.Password);

        db.Users.Add(user);
        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            // Race condition: another request registered the same email/nickname
            // between our AnyAsync check and this insert. The unique index rejected
            // it, so we report "taken" instead of crashing with a 500.
            return null;
        }

        // Return the entity: the endpoint needs it to create a token, and maps it with
        // ToResponse() before sending, so PasswordHash never leaves the server.
        return user;
    }

    public async Task<User?> ValidateCredentialsAsync(LoginRequest request)
    {
        var identifier = request.Identifier.Trim().ToLowerInvariant();

        // Nicknames can't contain '@' (regex in RegisterRequest), so an '@'
        // means the user typed an email. Each branch uses its own unique index.
        var user = identifier.Contains('@')
            ? await db.Users.SingleOrDefaultAsync(u => u.Email == identifier)
            : await db.Users.SingleOrDefaultAsync(u => u.NormalizedNickname == identifier);

        if (user is null)
        {
            // Hash anyway and throw the result away. Without this, "unknown user"
            // answers in ~1 ms while "wrong password" takes ~100 ms (hashing is slow on
            // purpose), and an attacker could time responses to learn which
            // emails/nicknames have accounts (user enumeration).
            passwordHasher.VerifyHashedPassword(DummyUser, DummyPasswordHash, request.Password);
            return null;
        }

        var result = passwordHasher.VerifyHashedPassword(user, user.PasswordHash, request.Password);

        switch (result)
        {
            case PasswordVerificationResult.Failed:
                return null;

            case PasswordVerificationResult.SuccessRehashNeeded:
                // Password is correct, but it was hashed with older/weaker settings
                // (e.g. fewer iterations). We have the plain password right now, so
                // this is the only moment we can upgrade the stored hash.
                user.PasswordHash = passwordHasher.HashPassword(user, request.Password);
                await db.SaveChangesAsync();
                return user;

            default: // Success
                return user;
        }
    }

    public async Task<UserResponse?> GetByIdAsync(Guid id)
    {
        // AsNoTracking: read-only query, EF doesn't need to watch it for changes.
        var user = await db.Users.AsNoTracking().SingleOrDefaultAsync(u => u.Id == id);
        return user is null ? null : ToResponse(user);
    }

    // One place that decides which fields are safe to send to clients.
    public static UserResponse ToResponse(User user) =>
        new(user.Id, user.Email, user.Nickname, user.CreatedAt);
}
