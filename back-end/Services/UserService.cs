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

        //Email already registered?
        var emailExists =await db.Users.AnyAsync(u => u.Email == normalizedEmail);
        if (emailExists)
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
        await db.SaveChangesAsync();

        //map the safe response DTO
        return new UserResponse(user.Id, user.Email, user.Nickname, user.CreatedAt);
    }
    public async Task<User> ValidateCredentialsAsync(LoginRequest request)
    {
        var identifier = request.Identifier.Trim().ToLowerInvariant();

        var user = await db.Users.SingleOrDefaultAsync(u =>
            u.Email == identifier || u.Nickname == identifier);

        if (user is null)
        {
            return null;
        }

        var result = passwordHasher.VerifyHashedPassword(user, user.PasswordHash, request.Password);

        return result == PasswordVerificationResult.Failed? null : user;
    }



}
