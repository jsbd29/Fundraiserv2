using System;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using Fundraiser.Data;
using Fundraiser.DTOs;
using Fundraiser.Models;


namespace Fundraiser.Services;


public class UserService(
    AppDbContext db,
    IPasswordHasher<User> passwordHasher) : IUserServices

{
    public async Task <UserResponse?> RegisterAsync(RegisterRequest request)
    {
        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        var normalizedNickname = request.Nickname.Trim().ToLowerInvariant();

        //Email or nickname already registered?
        var taken = await db.Users.AnyAsync(u =>
            u.Email == normalizedEmail || u.Nickname == normalizedNickname);
        if (taken)
        {
            return null;
        }

        //create user entity and hash the plain-text password
        var user =new User
        {
            Email = normalizedEmail,
            Nickname = normalizedNickname,
            PasswordHash = string.Empty
        };
        user.PasswordHash = passwordHasher.HashPassword(user, request.Password);

        //Save to Psql
        db.Users.Add(user);
        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            // Unique index hit by a concurrent registration with the same email/nickname
            return null;
        }

        //map the safe response DTO
        return new UserResponse(user.Id, user.Email, user.Nickname, user.CreatedAt);
    }
    public async Task<User?> ValidateCredentialsAsync(LoginRequest request)
    {
        var identifier = request.Identifier.Trim().ToLowerInvariant();

        // Nicknames can't contain '@', so this tells email and nickname apart
        var user = identifier.Contains('@')
            ? await db.Users.SingleOrDefaultAsync(u => u.Email == identifier)
            : await db.Users.SingleOrDefaultAsync(u => u.Nickname == identifier);

        if (user is null)
        {
            return null;
        }

        var result = passwordHasher.VerifyHashedPassword(user, user.PasswordHash, request.Password);

        return result == PasswordVerificationResult.Failed? null : user;
    }



}
