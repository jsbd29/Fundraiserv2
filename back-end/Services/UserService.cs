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
            PasswordHash = string.Empty
        };
        user.PasswordHash = passwordHasher.HashPassword(user, request.Password);

        //Save to Psql
        db.Users.Add(user);
        await db.SaveChangesAsync();

        //map the safe response DTO
        return new UserResponse(user.Id, user.Email, user.CreatedAt);
    }



}
